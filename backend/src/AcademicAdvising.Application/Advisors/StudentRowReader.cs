using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Application.Students;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Risk;

namespace AcademicAdvising.Application.Advisors;

/// <param name="StudentId">Opens the student's file.</param>
/// <param name="StudentNumber">The university number.</param>
/// <param name="FullNameAr">The Arabic name.</param>
/// <param name="Division">The admission division.</param>
/// <param name="Program">Null until streaming (Art. 11).</param>
/// <param name="AcademicLevel">1 to 4.</param>
/// <param name="Status">Active, Suspended, Dismissed, Graduated or Cancelled.</param>
/// <param name="CumulativeGpa">The last published one.</param>
/// <param name="Standing">The standing that belongs to it.</param>
/// <param name="IsAtRisk">An active student with an open risk or an active warning.</param>
/// <param name="ActiveWarning">The number of that warning, 1 or 2. Null without one.</param>
/// <param name="Risks">The open risks, the most severe first. Empty when only a warning needs follow-up.</param>
public sealed record AdvisorStudentRow(
    int StudentId, string StudentNumber, string FullNameAr, ReferenceItem Division, ReferenceItem? Program,
    byte AcademicLevel, StudentStatus Status, decimal? CumulativeGpa, StandingItem? Standing, bool IsAtRisk,
    byte? ActiveWarning, IReadOnlyList<OpenRisk> Risks);

/// <summary>Why a student needs follow-up, and what comes next. GET /risks has the details.</summary>
public sealed record OpenRisk(
    long RiskId, RiskType Type, RiskSeverity Severity, RiskStatus Status, string Reason, string? NextStep);

/// <summary>
/// Turns a page of students into rows with a few queries for the whole page. The averages follow the same
/// publication rule as the student's own file, so the advisor sees published results only.
/// </summary>
internal sealed class StudentRowReader(IAdvisorRepository advisors, IRiskRepository risks)
{
    public async Task<IReadOnlyList<AdvisorStudentRow>> ReadAsync(
        IReadOnlyList<AdvisedStudent> students, CancellationToken cancellationToken)
    {
        if (students.Count == 0)
        {
            return [];
        }

        var publications = await advisors.GetPublicationsAsync(cancellationToken);
        var summaries = (await advisors.GetSummariesAsync(
            [.. students.Select(s => s.Student.StudentId)], cancellationToken)).ToLookup(s => s.StudentId);
        var open = (await risks.GetOpenAsync(
            [.. students.Where(s => s.HasOpenRisk).Select(s => s.Student.StudentId)], cancellationToken))
            .ToLookup(r => r.StudentId);
        return [.. students.Select(Row)];

        AdvisorStudentRow Row(AdvisedStudent advised)
        {
            var student = advised.Student;
            var visibility = new ResultVisibility(publications, student.ProgramId);
            var latest = summaries[student.StudentId].LastOrDefault(s =>
                s.CumulativeGpa is not null && visibility.IsPublished(s.SemesterId, ResultType.CumulativeGpa));
            return new(
                student.StudentId, student.StudentNumber, student.User.FullNameAr,
                ReferenceItem.From(student.Division),
                student.Program is null ? null : ReferenceItem.From(student.Program), student.AcademicLevel,
                student.Status, latest?.CumulativeGpa,
                latest is null ? null : new(latest.StandingCode, latest.Standing.NameAr, latest.Standing.NameEn),
                advised.HasOpenRisk || advised.ActiveWarning is not null, advised.ActiveWarning,
                [
                    .. open[student.StudentId].OrderByDescending(r => r.Severity).ThenBy(r => r.RiskId)
                        .Select(r => new OpenRisk(
                            r.RiskId, r.RiskType, r.Severity, r.Status, r.ReasonText, r.RecommendedNextStep)),
                ]);
        }
    }
}
