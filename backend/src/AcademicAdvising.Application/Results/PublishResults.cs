using System.Text.Json;
using AcademicAdvising.Application.AcademicRecords;
using AcademicAdvising.Application.Common.Jobs;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Application.Students;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.Risk;
using FluentValidation;

namespace AcademicAdvising.Application.Results;

/// <summary>
/// Shows results of a closed semester to the students, or hides them again (BR-PUB-01). Each type is its own
/// decision, but an average never goes out before the final results that it comes from. Running it again changes
/// nothing and notifies nobody twice.
/// </summary>
/// <param name="SemesterId">The semester.</param>
/// <param name="Types">Final, SemesterGpa and CumulativeGpa. The others belong to Phase 2.</param>
/// <param name="Publish">False hides the results again.</param>
/// <param name="ProgramId">Null means every program. The row of a program wins over the one for all.</param>
/// <param name="CheckOnly">Shows the result and saves nothing.</param>
/// <param name="ActorUserId">Who runs it, when nobody is signed in.</param>
public sealed record PublishResults(
    int SemesterId, IReadOnlyList<ResultType> Types, bool Publish = true, int? ProgramId = null, bool CheckOnly = false,
    int? ActorUserId = null);

/// <param name="Saved">False for a check.</param>
/// <param name="Changed">The types that were not like this before.</param>
/// <param name="StudentsNotified">Students who heard about their results for the first time.</param>
/// <param name="RisksChecked">False when another risk check was running. The daily one catches up.</param>
public sealed record ResultsPublication(
    bool Saved, IReadOnlyList<ResultType> Changed, int StudentsNotified, bool RisksChecked);

internal sealed class PublishResultsValidator : AbstractValidator<PublishResults>
{
    public PublishResultsValidator()
    {
        RuleFor(c => c.Types).NotEmpty().WithName("أنواع النتائج");
        RuleForEach(c => c.Types)
            .Must(t => t is ResultType.Final or ResultType.SemesterGpa or ResultType.CumulativeGpa)
            .WithMessage("المتاح للنشر حاليًا: النتائج النهائية والمعدل الفصلي والمعدل التراكمي");
    }
}

internal sealed class PublishResultsHandler(
    IResultsRepository results, INotificationRepository notifications, INotifier notifier,
    ICommandHandler<RecalculateStudentSummaries, RecalculatedSummaries> recalculate,
    ICommandHandler<DetectRisks, RiskRunSummary> detectRisks, IJobLock jobLock, IRequestContext context,
    IUnitOfWork unitOfWork, TimeProvider clock) : ICommandHandler<PublishResults, ResultsPublication>
{
    public async Task<Result<ResultsPublication>> HandleAsync(
        PublishResults request, CancellationToken cancellationToken)
    {
        Result<ResultsPublication> result = Error.Conflict();
        await using (var held = await jobLock.TryAcquireAsync(ResultsJob.Name, cancellationToken))
        {
            if (held is null)
            {
                return ResultsJob.IsRunning();
            }

            await unitOfWork.TryInTransactionAsync(async token =>
            {
                result = await ChangeAsync(request, token);
                return result.IsSuccess && !request.CheckOnly;
            }, cancellationToken);
        }

        if (!result.IsSuccess || request.CheckOnly)
        {
            return result;
        }

        // The check reads published results only, so this is the moment it finds the new risks.
        var risks = await detectRisks.HandleAsync(new(RunTrigger.GradePosted), cancellationToken);
        return result.Value with { RisksChecked = risks.IsSuccess };
    }

    private async Task<Result<ResultsPublication>> ChangeAsync(
        PublishResults request, CancellationToken cancellationToken)
    {
        if (await results.GetSemesterAsync(request.SemesterId, cancellationToken) is not { } semester)
        {
            return Error.NotFound("الفصل الدراسي غير موجود");
        }

        if (semester.Status != SemesterStatus.Closed)
        {
            return Error.Conflict("النشر يتم بعد إغلاق الفصل وحساب المعدلات", "SEMESTER_NOT_CLOSED");
        }

        if (request.ProgramId is { } programId && !await results.ProgramExistsAsync(programId, cancellationToken))
        {
            return Error.NotFound("البرنامج غير موجود");
        }

        var rows = (await results.GetPublicationsAsync(semester.SemesterId, cancellationToken)).ToList();
        var changed = request.Types.Distinct().Where(type => Change(request, type, rows)).ToList();
        if (PublicationPolicy.RevealsHiddenResults(rows))
        {
            return Error.Conflict(
                "المعدل يكشف النتائج النهائية، فلا يظهر قبلها. انشر النتائج النهائية معه، أو اسحب المعدلات معها",
                "FINAL_NOT_PUBLISHED");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var students = changed.Count == 0
            ? []
            : (await results.GetGradedStudentsAsync(semester.SemesterId, cancellationToken))
                .Where(s => request.ProgramId is null || s.ProgramId == request.ProgramId).ToList();
        if (changed.Contains(ResultType.CumulativeGpa))
        {
            // A warning ends when the CGPA that ended it is published.
            foreach (var student in students)
            {
                await recalculate.HandleAsync(new(student.StudentId), cancellationToken);
            }
        }

        var notified = request.Publish ? await NotifyAsync(semester, students, rows, cancellationToken) : 0;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ResultsPublication(!request.CheckOnly, changed, notified, RisksChecked: false);
    }

    /// <summary>False when the results of this type are already as asked.</summary>
    private bool Change(PublishResults request, ResultType type, List<GradePublication> rows)
    {
        var row = rows.SingleOrDefault(r => r.ResultType == type && r.ProgramId == request.ProgramId);

        // Without a row the results are hidden. A program still needs its own row to differ from the one for all.
        if (row is null ? !request.Publish && request.ProgramId is null : row.IsPublished == request.Publish)
        {
            return false;
        }

        if (row is null)
        {
            row = new(request.SemesterId, type, request.ProgramId);
            rows.Add(row);
            results.Add(row);
        }

        var (actor, now) = (ActorOf(request), clock.GetUtcNow().UtcDateTime);
        if (request.Publish)
        {
            row.Publish(actor, now);
        }
        else
        {
            row.Unpublish(actor);
        }

        results.Add(new AuditLog(
            actor, request.Publish ? "RESULTS_PUBLISHED" : "RESULTS_WITHDRAWN", nameof(Semester),
            $"{request.SemesterId}", AuditCategory.Publish, now, correlationId: context.CorrelationId,
            ipAddress: context.IpAddress,
            newValues: JsonSerializer.Serialize(new { ResultType = $"{type}", request.ProgramId })));
        return true;
    }

    private int ActorOf(PublishResults request) => context.UserId ?? request.ActorUserId
        ?? throw new InvalidOperationException("Somebody must be responsible for a publication.");

    private async Task<int> NotifyAsync(
        Semester semester, List<GradedStudent> students, List<GradePublication> rows, CancellationToken cancellationToken)
    {
        var notified = 0;
        var content = new NotificationContent(
            "RESULTS_PUBLISHED", NotificationCategory.Results, $"تم نشر نتيجة {NameOf(semester)}",
            "يمكنك عرض النتيجة من السجل الأكاديمي.", $"RESULTS_PUBLISHED:{semester.SemesterId}",
            RelatedEntity: nameof(Semester), RelatedEntityId: semester.SemesterId);
        foreach (var student in students)
        {
            // The program's own row can still hide what was published for all.
            if (new ResultVisibility(rows, student.ProgramId).IsPublished(semester.SemesterId, ResultType.Final)
                && !await notifications.ExistsAsync(student.UserId, content.DedupKey!, cancellationToken))
            {
                await notifier.NotifyAsync(student.UserId, content, cancellationToken);
                notified++;
            }
        }

        return notified;
    }

    private static string NameOf(Semester semester)
    {
        var term = semester.Term switch
        {
            Term.First => "الفصل الأول",
            Term.Second => "الفصل الثاني",
            _ => "الفصل الصيفي",
        };
        return $"{term} {semester.AcademicYear}";
    }
}
