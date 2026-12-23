using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Streaming;

namespace AcademicAdvising.Application.Streaming;

/// <summary>
/// Distributes the students of one round over the programs (Art. 11). In Phase 1 the team runs it as a command.
/// The coordinator's screen of Phase 2 uses the same handler. A round is decided once: running it again changes
/// nothing and gives the same answer.
/// </summary>
/// <param name="RoundSemesterId">The summer semester.</param>
/// <param name="CheckOnly">Shows the result and saves nothing.</param>
/// <param name="ActorUserId">Who runs it, when nobody is signed in.</param>
public sealed record RunStreaming(int RoundSemesterId, bool CheckOnly = false, int? ActorUserId = null);

/// <param name="Saved">False for a check, and when the round was already decided.</param>
/// <param name="AlreadyDecided">The numbers are those of the earlier run.</param>
/// <param name="Assigned">Students with a program.</param>
/// <param name="Tied">Students who wait for the faculty.</param>
/// <param name="Exhausted">Students whose choices were all full.</param>
/// <param name="NotConsidered">Students who chose but were not eligible.</param>
/// <param name="WithoutChoices">Eligible students without a program who chose nothing.</param>
/// <param name="Programs">The programs that somebody got or is tied for.</param>
public sealed record StreamingRun(
    bool Saved, bool AlreadyDecided, int Assigned, int Tied, int Exhausted, int NotConsidered, int WithoutChoices,
    IReadOnlyList<ProgramSeats> Programs);

public sealed record ProgramSeats(int ProgramId, string NameAr, int Capacity, int Assigned, int Tied);

internal sealed class RunStreamingHandler(
    IStreamingRepository streaming, IAcademicRuleRepository rules, IAuditTrail audit, IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<RunStreaming, StreamingRun>
{
    public async Task<Result<StreamingRun>> HandleAsync(RunStreaming request, CancellationToken cancellationToken)
    {
        if (await streaming.GetSemesterAsync(request.RoundSemesterId, cancellationToken) is not { } round)
        {
            return Error.NotFound("الفصل الدراسي غير موجود");
        }

        if (round.Term != Term.Summer || round.Status != SemesterStatus.Closed)
        {
            return Error.Conflict("التشعيب يتم بعد إغلاق الفصل الصيفي (مادة 11)", "SUMMER_NOT_CLOSED");
        }

        Result<StreamingRun> result = Error.Conflict();
        await unitOfWork.ExecuteInTransactionAsync(
            async token => result = await RunAsync(request, round, token), cancellationToken);
        return result;
    }

    private async Task<Result<StreamingRun>> RunAsync(
        RunStreaming request, Semester round, CancellationToken cancellationToken)
    {
        await streaming.LockRoundAsync(round.SemesterId, cancellationToken);
        var choices = (await streaming.GetRoundChoicesAsync(round.SemesterId, cancellationToken))
            .GroupBy(c => c.StudentId).ToDictionary(g => g.Key, g => g.ToList());
        var ruleSet = new RuleSet(await rules.GetActiveAsync(null, round.SemesterId, cancellationToken));
        var eligible = (await streaming.GetCandidatesAsync(round, cancellationToken))
            .Where(c => StreamingEligibility.Of(c.Progress, ruleSet).IsEligible).ToList();
        var programs = await streaming.GetProgramsAsync(cancellationToken);
        var capacities = await ReadCapacitiesAsync(programs, round, cancellationToken);
        var withoutChoices = eligible.Count(c => !choices.ContainsKey(c.StudentId));

        if (await streaming.IsDecidedAsync(round.SemesterId, cancellationToken))
        {
            return Summarize(choices.Values, programs, capacities, withoutChoices, saved: false, alreadyDecided: true);
        }

        var applicants = eligible.Where(c => choices.ContainsKey(c.StudentId)).ToList();
        if (applicants.Count(a => a.Cgpa is null) is > 0 and var missing)
        {
            return Error.Conflict(
                $"يوجد {missing} طالب بدون معدل تراكمي محسوب. أعد حساب ملخصات الفصول أولًا", "SUMMARY_MISSING");
        }

        if (await streaming.GetSemesterAfterAsync(round, cancellationToken) is not { } start)
        {
            return Error.Conflict(
                "أضف الفصل الأول من العام التالي أولًا، لأن خطة البرنامج تبدأ منه", "NEXT_SEMESTER_MISSING");
        }

        var taken = await streaming.CountStartedAsync(start.StartDate, cancellationToken);
        var seats = programs.Where(p => p.IsActive).ToDictionary(
            p => p.ProgramId, p => Math.Max(0, capacities[p.ProgramId] - taken.GetValueOrDefault(p.ProgramId)));
        var placements = StreamingAllocator.Allocate(
            applicants.Select(a => new StreamingApplicant(
                a.StudentId, a.Cgpa!.Value, [.. choices[a.StudentId].Select(c => c.ProgramId)])),
            seats);

        var plans = await streaming.GetProgramPlansAsync(start.StartDate, cancellationToken);
        var withoutPlan = programs.Where(p => !plans.ContainsKey(p.ProgramId)
            && placements.Any(r => r.Kind == PlacementKind.Assigned && r.ProgramId == p.ProgramId)).ToList();
        if (withoutPlan.Count > 0)
        {
            return Error.Conflict(
                $"لا توجد خطة دراسية مفعلة لبرامج: {string.Join("، ", withoutPlan.Select(p => p.NameAr))}",
                "PROGRAM_PLAN_MISSING");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var placement in placements)
        {
            StreamingDecision.Record(choices[placement.StudentId], placement, now);
        }

        if (!request.CheckOnly)
        {
            await SaveAsync(request, choices, placements, plans, start.StartDate, cancellationToken);
        }

        return Summarize(
            choices.Values, programs, capacities, withoutChoices, saved: !request.CheckOnly, alreadyDecided: false);
    }

    /// <summary>Gives the students their program and moves them from the division plan to its plan (BR-STR-06).</summary>
    private async Task SaveAsync(
        RunStreaming request, Dictionary<int, List<StudentProgramChoice>> choices,
        IReadOnlyList<StreamingPlacement> placements, IReadOnlyDictionary<int, int> plans, DateOnly start,
        CancellationToken cancellationToken)
    {
        var programOf = placements.Where(p => p.Kind == PlacementKind.Assigned)
            .ToDictionary(p => p.StudentId, p => p.ProgramId!.Value);
        foreach (var (studentId, programId) in programOf)
        {
            var student = choices[studentId][0].Student;
            student.AssignProgram(programId);
            audit.Record("STUDENT_STREAMED", AuditCategory.PlanChange, student.UserId, request.ActorUserId);
        }

        foreach (var plan in await streaming.GetCurrentPlansAsync(programOf.Keys, cancellationToken))
        {
            plan.End(start);
        }

        // The old plans end first: the database allows one current plan for a student.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        foreach (var (studentId, programId) in programOf)
        {
            streaming.Add(new StudentStudyPlan(studentId, plans[programId], start));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Dictionary<int, int>> ReadCapacitiesAsync(
        IReadOnlyList<StreamingProgram> programs, Semester round, CancellationToken cancellationToken)
    {
        var capacities = new Dictionary<int, int>();
        foreach (var program in programs)
        {
            var active = await rules.GetActiveAsync(program.ProgramId, round.SemesterId, cancellationToken);
            capacities[program.ProgramId] = new RuleSet(active).Int(AcademicRuleCodes.StreamingCapacity);
        }

        return capacities;
    }

    // Reads the choices and not the placements, so a second run reports the same numbers.
    private static StreamingRun Summarize(
        IReadOnlyCollection<List<StudentProgramChoice>> choices, IReadOnlyList<StreamingProgram> programs,
        Dictionary<int, int> capacities, int withoutChoices, bool saved, bool alreadyDecided)
    {
        var results = choices.ToLookup(c => StreamingDecision.Read(c, roundDecided: true));
        var assigned = results[StreamingResult.Assigned]
            .CountBy(c => c.Single(x => x.Outcome == ChoiceOutcome.Assigned).ProgramId).ToDictionary();
        var tied = results[StreamingResult.Tied]
            .CountBy(c => StreamingDecision.TiedProgramId(c)!.Value).ToDictionary();
        return new(
            saved, alreadyDecided, results[StreamingResult.Assigned].Count(), results[StreamingResult.Tied].Count(),
            results[StreamingResult.Exhausted].Count(), results[StreamingResult.NotConsidered].Count(), withoutChoices,
            [
                .. from program in programs
                   let seats = new ProgramSeats(
                       program.ProgramId, program.NameAr, capacities[program.ProgramId],
                       assigned.GetValueOrDefault(program.ProgramId), tied.GetValueOrDefault(program.ProgramId))
                   where seats.Assigned + seats.Tied > 0
                   select seats,
            ]);
    }
}
