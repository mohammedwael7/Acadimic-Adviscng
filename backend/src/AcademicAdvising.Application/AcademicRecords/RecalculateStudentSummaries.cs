using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Application.AcademicRecords;

/// <summary>
/// Rebuilds the official figures of a student's closed semesters. Semester close, imports and grade
/// corrections use it, and running it again gives the same rows.
/// </summary>
public sealed record RecalculateStudentSummaries(int StudentId);

/// <param name="Semesters">How many semesters have figures.</param>
/// <param name="AcademicLevel">The level after the last one.</param>
/// <param name="Standing">Null when no semester has results yet.</param>
/// <param name="DismissalRisk">The last semester stayed low after the second warning. Only a flag.</param>
public sealed record RecalculatedSummaries(
    int Semesters, byte AcademicLevel, StandingCode? Standing, bool DismissalRisk);

internal sealed class RecalculateStudentSummariesHandler(
    IStudentRepository students, IEnrollmentRepository enrollments, ICurriculumRepository curricula,
    IAcademicRuleRepository rules, IStudentSummaryRepository summaries, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<RecalculateStudentSummaries, RecalculatedSummaries>
{
    public async Task<Result<RecalculatedSummaries>> HandleAsync(
        RecalculateStudentSummaries request, CancellationToken cancellationToken)
    {
        if (await students.GetByIdAsync(request.StudentId, cancellationToken) is not { } student)
        {
            return Error.NotFound("الطالب غير موجود");
        }

        var outcomes = AcademicHistory.Calculate(
            await curricula.GetForStudentAsync(student.StudentId, cancellationToken),
            await ReadSemestersAsync(student, cancellationToken));
        var existing = (await summaries.GetAllAsync(student.StudentId, cancellationToken))
            .ToDictionary(s => s.SemesterId);
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var outcome in outcomes)
        {
            if (existing.TryGetValue(outcome.SemesterId, out var summary))
            {
                summary.Recalculate(outcome.Figures, now);
            }
            else
            {
                summaries.Add(new(student.StudentId, outcome.SemesterId, outcome.Figures, now));
            }
        }

        var last = outcomes.LastOrDefault();

        // Never down: a corrected grade that would lower the level is a decision for the college.
        while (student.Status == StudentStatus.Active && student.AcademicLevel < last?.Figures.AcademicLevel)
        {
            student.PromoteToNextLevel();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new RecalculatedSummaries(
            outcomes.Count, student.AcademicLevel, last?.Figures.StandingCode, last?.DismissalRisk ?? false);
    }

    private async Task<List<SemesterResults>> ReadSemestersAsync(Student student, CancellationToken cancellationToken)
    {
        var scale = await rules.GetGradeScaleAsync(cancellationToken);
        var record = await enrollments.GetClosedRecordAsync(student.StudentId, cancellationToken);
        var semesters = new List<SemesterResults>();

        // GroupBy keeps the order of the record, which is oldest first.
        foreach (var enrolled in record.GroupBy(e => e.SemesterId))
        {
            var active = await rules.GetActiveAsync(student.ProgramId, enrolled.Key, cancellationToken);
            semesters.Add(new(enrolled.Key, enrolled.First().Semester.Term, new RuleSet(active),
                [.. enrolled.Select(e => CourseResult.From(e, scale)).OfType<CourseResult>()]));
        }

        return semesters;
    }
}
