using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Streaming;

namespace AcademicAdvising.Application.Streaming;

/// <summary>The signed-in advisor's students whom the distribution left to the faculty (DEC-21).</summary>
public sealed record GetStreamingCases;

/// <param name="StudentId">The student.</param>
/// <param name="StudentNameAr">The name.</param>
/// <param name="AcademicYear">The year of the round.</param>
/// <param name="Reason">Tied or Exhausted.</param>
/// <param name="TiedProgramNameAr">The program with the disputed seat. Null when the choices are used up.</param>
/// <param name="NotifiedAt">When the advisor sent the notice. Null until then.</param>
public sealed record StreamingCase(
    int StudentId, string StudentNameAr, string AcademicYear, StreamingResult Reason, string? TiedProgramNameAr,
    DateTime? NotifiedAt);

internal sealed class GetStreamingCasesHandler(IRequestContext context, IStreamingRepository streaming)
    : IQueryHandler<GetStreamingCases, IReadOnlyList<StreamingCase>>
{
    public async Task<Result<IReadOnlyList<StreamingCase>>> HandleAsync(
        GetStreamingCases request, CancellationToken cancellationToken)
    {
        var open = OpenCase.From(await streaming.GetUnresolvedAsync(context.RequiredUserId(), cancellationToken));
        var notices = await streaming.GetNoticeTimesAsync([.. open.Select(c => c.DedupKey)], cancellationToken);
        return open.Select(c => new StreamingCase(
            c.StudentId, c.StudentNameAr, c.AcademicYear, c.Reason, c.TiedProgramNameAr,
            notices.TryGetValue(c.DedupKey, out var at) ? at : null)).ToList();
    }
}

/// <summary>Tells the student of an open case to see the faculty council or student affairs.</summary>
/// <param name="StudentId">One of the signed-in advisor's students.</param>
public sealed record NotifyStreamingCase(int StudentId);

internal sealed class NotifyStreamingCaseHandler(
    IRequestContext context, IStreamingRepository streaming, IUserRepository users, INotifier notifier,
    IUnitOfWork unitOfWork) : ICommandHandler<NotifyStreamingCase, Done>
{
    public async Task<Result<Done>> HandleAsync(NotifyStreamingCase request, CancellationToken cancellationToken)
    {
        // The query returns the advisor's own students only, so somebody else's student is simply not found.
        var open = OpenCase.From(await streaming.GetUnresolvedAsync(context.RequiredUserId(), cancellationToken))
            .SingleOrDefault(c => c.StudentId == request.StudentId);
        if (open is null)
        {
            return Error.NotFound();
        }

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // Two clicks at the same moment wait here, and the second one finds the notification of the first.
            await users.GetForUpdateAsync(open.StudentUserId, token);
            await notifier.NotifyAsync(open.StudentUserId, open.Notice(), token);
            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return new Done();
    }
}

internal sealed record OpenCase(
    int StudentId, int StudentUserId, string StudentNameAr, int RoundSemesterId, string AcademicYear,
    StreamingResult Reason, string? TiedProgramNameAr)
{
    /// <summary>One notice for each student and round. The student is part of the key, so the key is unique.</summary>
    public string DedupKey => $"STREAMING_REVIEW:{RoundSemesterId}:{StudentId}";

    /// <summary>One case for each student, about their latest round.</summary>
    public static List<OpenCase> From(IReadOnlyList<DecidedChoice> choices) =>
    [
        .. from student in choices.GroupBy(c => c.Choice.StudentId)
           let round = student.GroupBy(c => (c.Choice.RoundSemesterId, c.RoundStart)).MaxBy(g => g.Key.RoundStart)
           let first = round.First()
           let reason = StreamingDecision.Read([.. round.Select(c => c.Choice)], roundDecided: true)
           where reason is StreamingResult.Tied or StreamingResult.Exhausted
           let tiedId = StreamingDecision.TiedProgramId(round.Select(c => c.Choice))
           orderby first.StudentNameAr, student.Key
           select new OpenCase(
               student.Key, first.StudentUserId, first.StudentNameAr, round.Key.RoundSemesterId, first.AcademicYear,
               reason, round.SingleOrDefault(c => c.Choice.ProgramId == tiedId)?.ProgramNameAr),
    ];

    public NotificationContent Notice() => new(
        "STREAMING_REVIEW", NotificationCategory.Streaming, "مراجعة بخصوص التشعيب",
        (Reason == StreamingResult.Tied
            ? $"تساوى معدلك التراكمي مع طلاب آخرين على آخر المقاعد المتاحة في برنامج {TiedProgramNameAr}."
            : "لم يتوفر مكان في أي من البرامج التي اخترتها.")
        + " برجاء مراجعة مجلس الكلية أو شؤون الطلاب.",
        DedupKey, RelatedEntity: nameof(Student), RelatedEntityId: StudentId);
}
