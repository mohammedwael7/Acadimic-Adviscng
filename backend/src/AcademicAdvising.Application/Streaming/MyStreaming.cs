using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Streaming;
using FluentValidation;

namespace AcademicAdvising.Application.Streaming;

/// <summary>The signed-in student's streaming page.</summary>
public sealed record GetMyStreaming;

/// <param name="OpenRound">Where the student can save choices now. Null when nothing is open for them.</param>
/// <param name="Eligibility">Counts published results only. Null until the calendar has a round.</param>
/// <param name="MaxChoices">The most programs the student may choose.</param>
/// <param name="Programs">What the student's division may choose.</param>
/// <param name="ChoicesYear">The academic year of <paramref name="Choices"/>.</param>
/// <param name="Choices">The latest saved choices, in the order of preference.</param>
/// <param name="Result">What happened to the choices. Null when there are none.</param>
/// <param name="AssignedProgramId">The student's program.</param>
public sealed record MyStreaming(
    StreamingRound? OpenRound, StreamingEligibility? Eligibility, int? MaxChoices,
    IReadOnlyList<ProgramOption> Programs, string? ChoicesYear, IReadOnlyList<SavedChoice> Choices,
    StreamingResult? Result, int? AssignedProgramId);

public sealed record StreamingRound(int SemesterId, string AcademicYear);

public sealed record ProgramOption(int ProgramId, string Code, string NameAr);

public sealed record SavedChoice(int ProgramId, int Order, ChoiceOutcome Outcome);

internal sealed class GetMyStreamingHandler(
    IStudentScope scope, IStudentRepository students, IStreamingRepository streaming, IAcademicRuleRepository rules)
    : IQueryHandler<GetMyStreaming, MyStreaming>
{
    public async Task<Result<MyStreaming>> HandleAsync(GetMyStreaming request, CancellationToken cancellationToken)
    {
        var id = await scope.ResolveAsync("me", cancellationToken);
        if (!id.IsSuccess)
        {
            return id.Error!;
        }

        var student = (await students.GetByIdAsync(id.Value, cancellationToken))!;
        var current = await streaming.GetCurrentRoundAsync(cancellationToken);
        var isOpen = current is not null && student is { Status: StudentStatus.Active, ProgramId: null }
            && !await streaming.IsDecidedAsync(current.SemesterId, cancellationToken);
        var ruleSet = current is null
            ? null
            : new RuleSet(await rules.GetActiveAsync(null, current.SemesterId, cancellationToken));

        var latest = await streaming.GetLatestRoundAsync(student.StudentId, cancellationToken);
        var choices = latest is null
            ? []
            : await streaming.GetChoicesAsync(student.StudentId, latest.SemesterId, cancellationToken);
        return new MyStreaming(
            isOpen ? new(current!.SemesterId, current.AcademicYear) : null,
            ruleSet is null ? null : StreamingEligibility.Of(
                await streaming.GetPublishedProgressAsync(student.StudentId, cancellationToken), ruleSet),
            ruleSet is null ? null : ChoiceLimit.Of(ruleSet),
            [.. (await streaming.GetProgramsOfDivisionAsync(student.DivisionId, cancellationToken))
                .Select(p => new ProgramOption(p.ProgramId, p.Code, p.NameAr))],
            latest?.AcademicYear,
            [.. choices.Select(c => new SavedChoice(c.ProgramId, c.PreferenceOrder, c.Outcome))],
            await ReadResultAsync(student, latest?.SemesterId, choices, cancellationToken),
            student.ProgramId);
    }

    private async Task<StreamingResult?> ReadResultAsync(
        Student student, int? roundId, IReadOnlyList<StudentProgramChoice> choices,
        CancellationToken cancellationToken)
    {
        // The faculty can give a program after a tie. The choices then still show the tie.
        if (student.ProgramId is not null)
        {
            return StreamingResult.Assigned;
        }

        return roundId is null
            ? null
            : StreamingDecision.Read(choices, await streaming.IsDecidedAsync(roundId.Value, cancellationToken));
    }
}

/// <summary>Replaces the signed-in student's choices of the open round. The order of the list is the preference.</summary>
public sealed record SaveMyChoices(IReadOnlyList<int> ProgramIds);

internal sealed class SaveMyChoicesValidator : AbstractValidator<SaveMyChoices>
{
    public SaveMyChoicesValidator()
    {
        RuleFor(r => r.ProgramIds).NotEmpty().WithMessage("اختر برنامجًا واحدًا على الأقل");
        RuleFor(r => r.ProgramIds).Must(ids => ids is null || ids.Distinct().Count() == ids.Count)
            .WithMessage("لا يمكن اختيار نفس البرنامج مرتين");
    }
}

internal sealed class SaveMyChoicesHandler(
    IStudentScope scope, IStudentRepository students, IStreamingRepository streaming, IAcademicRuleRepository rules,
    IUnitOfWork unitOfWork) : ICommandHandler<SaveMyChoices, Done>
{
    public async Task<Result<Done>> HandleAsync(SaveMyChoices request, CancellationToken cancellationToken)
    {
        var id = await scope.ResolveAsync("me", cancellationToken);
        if (!id.IsSuccess)
        {
            return id.Error!;
        }

        if (await streaming.GetCurrentRoundAsync(cancellationToken) is not { } round)
        {
            return Error.Conflict("تسجيل الرغبات غير متاح الآن", "NO_STREAMING_ROUND");
        }

        Result<Done> result = Error.Conflict();
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // First the lock and then the reads, or a distribution that just finished would go unnoticed.
            await streaming.LockRoundAsync(round.SemesterId, token);
            result = await SaveAsync(id.Value, round.SemesterId, request.ProgramIds, token);
        }, cancellationToken);
        return result;
    }

    private async Task<Result<Done>> SaveAsync(
        int studentId, int roundId, IReadOnlyList<int> programIds, CancellationToken cancellationToken)
    {
        var student = (await students.GetByIdAsync(studentId, cancellationToken))!;
        if (student.ProgramId is not null)
        {
            return Error.Conflict("تم توزيعك على برنامج بالفعل", "ALREADY_STREAMED");
        }

        if (student.Status != StudentStatus.Active)
        {
            return Error.Conflict("حالة القيد لا تسمح بتسجيل الرغبات", "STUDENT_NOT_ACTIVE");
        }

        if (await streaming.IsDecidedAsync(roundId, cancellationToken))
        {
            return Error.Conflict("تم توزيع الطلاب في هذه الجولة، ولا يمكن تعديل الرغبات", "STREAMING_DECIDED");
        }

        var ruleSet = new RuleSet(await rules.GetActiveAsync(null, roundId, cancellationToken));
        var allowed = await streaming.GetProgramsOfDivisionAsync(student.DivisionId, cancellationToken);
        if (Check(programIds, ChoiceLimit.Of(ruleSet), allowed) is { Count: > 0 } violations)
        {
            return Error.RuleViolation("الرغبات لا تطابق قواعد التشعيب", violations);
        }

        var saved = await streaming.GetChoicesAsync(studentId, roundId, cancellationToken);
        if (saved.Select(c => c.ProgramId).SequenceEqual(programIds))
        {
            return new Done();
        }

        foreach (var choice in saved)
        {
            streaming.Remove(choice);
        }

        // The old rows go first: the database allows each order and each program once.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        foreach (var (index, programId) in programIds.Index())
        {
            streaming.Add(new StudentProgramChoice(studentId, programId, (byte)(index + 1), roundId));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new Done();
    }

    private static List<RuleViolation> Check(
        IReadOnlyList<int> programIds, int limit, IReadOnlyList<StreamingProgram> allowed)
    {
        var violations = new List<RuleViolation>();
        if (programIds.Count > limit)
        {
            violations.Add(new(AcademicRuleCodes.MaxStreamingPreferences, ValidationSeverity.Fail,
                $"الحد الأقصى {limit} رغبات"));
        }

        if (programIds.Except(allowed.Select(p => p.ProgramId)).Any())
        {
            violations.Add(new("STREAMING_DIVISION", ValidationSeverity.Fail,
                "أحد البرامج غير متاح لشعبتك (مادة 11)"));
        }

        return violations;
    }
}

internal static class ChoiceLimit
{
    /// <summary>A rule above the limit of the database column would only fail on save.</summary>
    public static int Of(RuleSet rules) => Math.Min(
        rules.Int(AcademicRuleCodes.MaxStreamingPreferences), StudentProgramChoice.MaxPreferences);
}
