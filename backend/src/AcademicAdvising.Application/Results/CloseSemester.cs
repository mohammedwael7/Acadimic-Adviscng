using System.Text.Json;
using AcademicAdvising.Application.AcademicRecords;
using AcademicAdvising.Application.Common.Jobs;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Risk;

namespace AcademicAdvising.Application.Results;

/// <summary>
/// Closes a semester whose results are complete: it locks them and gives every student the averages, the level, the
/// standing and the warnings of Art. 22. Students see none of it before <see cref="PublishResults"/>. Running it
/// again on a closed semester calculates the same figures again, which is how a corrected grade takes effect.
/// In Phase 1 the team runs it as a command. The coordinator's screen of Phase 2 uses the same handler.
/// </summary>
/// <param name="SemesterId">The semester.</param>
/// <param name="CheckOnly">Shows the result and saves nothing.</param>
/// <param name="ActorUserId">Who runs it, when nobody is signed in.</param>
public sealed record CloseSemester(int SemesterId, bool CheckOnly = false, int? ActorUserId = null);

/// <param name="Saved">False for a check.</param>
/// <param name="AlreadyClosed">The semester was closed before, so this only calculated again.</param>
/// <param name="Students">Students with a result in the semester.</param>
/// <param name="FirstWarnings">New first warnings.</param>
/// <param name="SecondWarnings">New second warnings.</param>
/// <param name="WarningsResolved">Warnings that ended.</param>
/// <param name="WarningsCancelled">Warnings that a corrected grade removed.</param>
/// <param name="DismissalRisks">Students still low after the second warning. The college council decides.</param>
/// <param name="RisksChecked">False when another risk check was running. The daily one catches up.</param>
public sealed record SemesterClosing(
    bool Saved, bool AlreadyClosed, int Students, int FirstWarnings, int SecondWarnings, int WarningsResolved,
    int WarningsCancelled, int DismissalRisks, bool RisksChecked);

internal sealed class CloseSemesterHandler(
    IResultsRepository results, ICommandHandler<RecalculateStudentSummaries, RecalculatedSummaries> recalculate,
    ICommandHandler<DetectRisks, RiskRunSummary> detectRisks, IJobLock jobLock, IRequestContext context,
    IUnitOfWork unitOfWork, TimeProvider clock) : ICommandHandler<CloseSemester, SemesterClosing>
{
    public async Task<Result<SemesterClosing>> HandleAsync(CloseSemester request, CancellationToken cancellationToken)
    {
        Result<SemesterClosing> result = Error.Conflict();
        await using (var held = await jobLock.TryAcquireAsync(ResultsJob.Name, cancellationToken))
        {
            if (held is null)
            {
                return ResultsJob.IsRunning();
            }

            // All or nothing: a semester that is closed for half of its students cannot happen.
            await unitOfWork.TryInTransactionAsync(async token =>
            {
                result = await CloseAsync(request, token);
                return result.IsSuccess && !request.CheckOnly;
            }, cancellationToken);
        }

        if (!result.IsSuccess || request.CheckOnly)
        {
            return result;
        }

        var risks = await detectRisks.HandleAsync(new(RunTrigger.SemesterClose), cancellationToken);
        return result.Value with { RisksChecked = risks.IsSuccess };
    }

    private async Task<Result<SemesterClosing>> CloseAsync(CloseSemester request, CancellationToken cancellationToken)
    {
        if (await results.GetSemesterAsync(request.SemesterId, cancellationToken) is not { } semester)
        {
            return Error.NotFound("الفصل الدراسي غير موجود");
        }

        if (semester.Status == SemesterStatus.Planned)
        {
            return Error.Conflict("الفصل الدراسي لم يبدأ بعد", "SEMESTER_NOT_STARTED");
        }

        // An absent student has a result too (غ), so a missing one is always work that is not finished.
        if (await results.CountWithoutResultAsync(semester.SemesterId, cancellationToken) is > 0 and var missing)
        {
            return Error.Conflict($"يوجد {missing} تسجيل بدون نتيجة. أكمل رصد الدرجات أولًا", "RESULTS_MISSING");
        }

        var alreadyClosed = semester.Status == SemesterStatus.Closed;
        if (!alreadyClosed)
        {
            semester.Close();
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var figures = new List<RecalculatedSummaries>();
        foreach (var student in await results.GetGradedStudentsAsync(semester.SemesterId, cancellationToken))
        {
            figures.Add((await recalculate.HandleAsync(new(student.StudentId), cancellationToken)).Value);
        }

        var closing = new SemesterClosing(
            !request.CheckOnly, alreadyClosed, figures.Count, figures.Sum(f => f.FirstWarnings),
            figures.Sum(f => f.SecondWarnings), figures.Sum(f => f.WarningsResolved),
            figures.Sum(f => f.WarningsCancelled), figures.Count(f => f.DismissalRisk), RisksChecked: false);
        results.Add(new AuditLog(
            context.UserId ?? request.ActorUserId, alreadyClosed ? "SEMESTER_RECALCULATED" : "SEMESTER_CLOSED",
            nameof(Semester), $"{semester.SemesterId}", AuditCategory.Grades, clock.GetUtcNow().UtcDateTime,
            correlationId: context.CorrelationId, ipAddress: context.IpAddress,
            newValues: JsonSerializer.Serialize(new
            {
                closing.Students,
                closing.FirstWarnings,
                closing.SecondWarnings,
                closing.WarningsResolved,
                closing.WarningsCancelled,
            })));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return closing;
    }
}

/// <summary>Closing and publishing touch the same rows, so only one of them runs at a time.</summary>
internal static class ResultsJob
{
    public const string Name = "semester-results";

    public static Error IsRunning() => Error.Conflict("توجد عملية أخرى على النتائج تعمل الآن", "RESULTS_JOB_IN_PROGRESS");
}
