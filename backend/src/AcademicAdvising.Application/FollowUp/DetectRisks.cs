using AcademicAdvising.Application.Common.Jobs;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.Risk;

namespace AcademicAdvising.Application.FollowUp;

/// <summary>
/// Checks every active student (BR-RSK-03). Running it again changes no risk that is still the same and notifies
/// nobody twice. It commits its own transactions, so call it after the action that caused it is saved.
/// </summary>
public sealed record DetectRisks(RunTrigger Trigger);

public sealed record RiskRunSummary(long RunId, int StudentsEvaluated, int RisksCreated, int RisksResolved);

internal sealed class DetectRisksHandler(
    IRiskRepository risks, IAcademicRuleRepository rules, INotifier notifier, IJobLock jobLock,
    IUnitOfWork unitOfWork, TimeProvider clock) : ICommandHandler<DetectRisks, RiskRunSummary>
{
    public const string AlreadyRunning = "RISK_RUN_IN_PROGRESS";
    private const int BatchSize = 200;

    private readonly Dictionary<int, RuleSet> _rules = [];

    public async Task<Result<RiskRunSummary>> HandleAsync(DetectRisks request, CancellationToken cancellationToken)
    {
        // Two checks at once would both find the same new risk.
        await using var held = await jobLock.TryAcquireAsync("risk-detection", cancellationToken);
        if (held is null)
        {
            return Error.Conflict("رصد الأخطار يعمل الآن", AlreadyRunning);
        }

        if (await risks.GetSemesterToCheckAsync(cancellationToken) is not { } semester)
        {
            return Error.NotFound("لا يوجد فصل دراسي جارٍ أو مغلق");
        }

        _rules.Clear();
        var run = new RiskDetectionRun(request.Trigger, semester.SemesterId, Now);
        risks.Add(run);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var studentIds = await risks.GetActiveStudentIdsAsync(cancellationToken);
        var (created, resolved) = (0, 0);
        foreach (var batch in studentIds.Chunk(BatchSize))
        {
            var candidates = await risks.GetCandidatesAsync(batch, semester, cancellationToken);
            var open = (await risks.GetOpenAsync(batch, cancellationToken)).ToLookup(r => r.StudentId);

            // A new risk gets its id in the first save, and its notification needs that id. Without the
            // transaction, a failure between the two would leave a risk that nobody is ever told about.
            await unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var news = new List<(RiskCandidate Student, AcademicRisk Risk)>();
                foreach (var student in candidates)
                {
                    var found = RiskDetector.Detect(student.Facts, await RulesAsync(student.ProgramId, semester, token));
                    var (added, ended) = Reconcile(student, found, open[student.Facts.StudentId], run, news);
                    created += added;
                    resolved += ended;
                }

                await unitOfWork.SaveChangesAsync(token);
                foreach (var (student, risk) in news)
                {
                    await NotifyAsync(student, risk, semester, token);
                }

                await unitOfWork.SaveChangesAsync(token);
            }, cancellationToken);
        }

        run.Finish(studentIds.Count, created, resolved, Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new RiskRunSummary(run.RunId, run.StudentsEvaluated, created, resolved);
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private (int Created, int Resolved) Reconcile(
        RiskCandidate student, IReadOnlyList<DetectedRisk> found, IEnumerable<AcademicRisk> openRisks,
        RiskDetectionRun run, List<(RiskCandidate, AcademicRisk)> news)
    {
        var (created, resolved) = (0, 0);
        var open = openRisks.Where(r => RiskDetector.Types.Contains(r.RiskType))
            .ToDictionary(r => (r.RiskType, r.ScopeKey));
        foreach (var detected in found)
        {
            if (open.Remove((detected.Type, detected.ScopeKey), out var risk))
            {
                // Only a new or a worse risk is news. "Still there" is not (BR-NOT-01).
                var isWorse = detected.Finding.Severity > risk.Severity;
                risk.Observe(detected.Finding, run);
                if (isWorse)
                {
                    news.Add((student, risk));
                }
            }
            else
            {
                risk = new(student.Facts.StudentId, run.SemesterId, detected.Type, detected.Finding, run, Now,
                    detected.ScopeKey);
                risks.Add(risk);
                news.Add((student, risk));
                created++;
            }
        }

        foreach (var ended in open.Values)
        {
            ended.Resolve(run, Now);
            resolved++;
        }

        return (created, resolved);
    }

    /// <summary>Tells the student and the current advisor (BR-RSK-04).</summary>
    private async Task NotifyAsync(
        RiskCandidate student, AcademicRisk risk, Semester semester, CancellationToken cancellationToken)
    {
        var isNew = risk.Status == RiskStatus.New;
        var text = risk.RecommendedNextStep is null ? risk.ReasonText : $"{risk.ReasonText}. {risk.RecommendedNextStep}.";
        var content = new NotificationContent(
            isNew ? "RISK_NEW" : "RISK_ESCALATED", NotificationCategory.Risk,
            isNew ? "خطر أكاديمي جديد" : "زادت شدة خطر أكاديمي", text,
            $"RISK:{risk.RiskId}:{risk.Status}:{risk.Severity}:{semester.SemesterId}", risk.RiskId);
        await notifier.NotifyAsync(student.UserId, content, cancellationToken);
        if (student.AdvisorUserId is { } advisor)
        {
            // By name only: the student's number is also the password.
            await notifier.NotifyAsync(advisor, content with
            {
                Title = $"{content.Title}: {student.FullNameAr}",
                Body = risk.ReasonText,
                RelatedEntity = "Student",
                RelatedEntityId = student.Facts.StudentId,
            }, cancellationToken);
        }
    }

    private async Task<RuleSet> RulesAsync(int? programId, Semester semester, CancellationToken cancellationToken)
    {
        // 0 stands for "no program yet", because a dictionary key cannot be null.
        if (!_rules.TryGetValue(programId ?? 0, out var set))
        {
            set = new(await rules.GetActiveAsync(programId, semester.SemesterId, cancellationToken));
            _rules.Add(programId ?? 0, set);
        }

        return set;
    }
}

/// <summary>
/// The scheduled check. The job asks often and this answers at most once a day, so a day is not missed when the
/// server was down at the hour itself.
/// </summary>
/// <param name="At">The hour, in UTC.</param>
public sealed record DetectRisksDaily(TimeOnly At);

internal sealed class DetectRisksDailyHandler(
    IRiskRepository risks, ICommandHandler<DetectRisks, RiskRunSummary> detect, TimeProvider clock)
    : ICommandHandler<DetectRisksDaily, Done>
{
    public async Task<Result<Done>> HandleAsync(DetectRisksDaily request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var due = now.Date + request.At.ToTimeSpan();
        due = due <= now ? due : due.AddDays(-1);
        if (await risks.HasFinishedRunAsync(RunTrigger.Scheduled, due, cancellationToken))
        {
            return new Done();
        }

        // Without a semester, or while another check runs, there is nothing to do until the next time.
        var result = await detect.HandleAsync(new(RunTrigger.Scheduled), cancellationToken);
        return result.Error is null or { Type: ErrorType.NotFound or ErrorType.Conflict } ? new Done() : result.Error;
    }
}
