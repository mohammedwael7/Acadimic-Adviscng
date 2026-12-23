using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Application.Students;

/// <param name="Student">A student id, or "me".</param>
public sealed record GetProgress(string Student);

/// <param name="TotalRequired">The hours of the whole degree (Art. 9).</param>
/// <param name="TotalEarned">Hours that count towards it. More than a category needs does not count.</param>
/// <param name="Percent">Earned out of required.</param>
/// <param name="Categories">The categories of the plans the student has now. Before streaming there is no major.</param>
/// <param name="TrainingCompleted">Always null: the database has no place for the summer training yet.</param>
/// <param name="EligibleToGraduate">
/// False when the hours or the average are missing. Otherwise null and never true, because the training of Art. 9
/// cannot be checked yet.
/// </param>
public sealed record StudentProgress(
    int TotalRequired, int TotalEarned, decimal Percent, IReadOnlyList<ProgressCategory> Categories,
    bool? TrainingCompleted, bool? EligibleToGraduate);

/// <param name="Code">UNIV, COLL, MAJOR, ELECT or GRADPROJ.</param>
/// <param name="NameAr">For display.</param>
/// <param name="Required">The minimum hours.</param>
/// <param name="Earned">All hours passed in the category, even above the minimum.</param>
public sealed record ProgressCategory(string Code, string NameAr, int Required, int Earned);

internal sealed class GetProgressHandler(
    IStudentScope scope, IStudentFileRepository files, StudentRecordReader records, ProgressCalculator calculator)
    : IQueryHandler<GetProgress, StudentProgress>
{
    public async Task<Result<StudentProgress>> HandleAsync(GetProgress request, CancellationToken cancellationToken)
    {
        var allowed = await scope.ResolveAsync(request.Student, cancellationToken);
        if (!allowed.IsSuccess)
        {
            return allowed.Error!;
        }

        var student = await files.GetStudentAsync(allowed.Value, cancellationToken);
        return await calculator.CalculateAsync(
            student, await records.ReadAsync(student, cancellationToken), cancellationToken);
    }
}

/// <summary>The progress that both the profile and the progress page show.</summary>
internal sealed class ProgressCalculator(
    IStudentFileRepository files, ICurriculumRepository curricula, IAcademicRuleRepository rules, TimeProvider clock)
{
    public async Task<StudentProgress> CalculateAsync(
        Student student, StudentRecord record, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var semesterId = await files.GetCurrentSemesterIdAsync(today, cancellationToken)
            ?? student.AdmissionSemesterId;
        var active = new RuleSet(await rules.GetActiveAsync(student.ProgramId, semesterId, cancellationToken));
        var progress = GraduationProgress.Of(
            await curricula.GetForStudentAsync(student.StudentId, cancellationToken), record.PassedCourseIds, active);
        var names = await files.GetCategoryNamesAsync(cancellationToken);

        var hoursAndAverage = progress.EarnedCredits >= progress.RequiredCredits
            && record.Latest?.CumulativeGpa >= active.Decimal(AcademicRuleCodes.MinCgpaGraduation);
        return new(progress.RequiredCredits, progress.EarnedCredits, progress.Percentage,
            [.. progress.Categories.Select(c => new ProgressCategory(c.Category, names[c.Category], c.Required, c.Earned))],
            TrainingCompleted: null, EligibleToGraduate: hoursAndAverage ? null : false);
    }
}
