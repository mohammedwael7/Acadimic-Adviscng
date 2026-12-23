using AcademicAdvising.Domain.AcademicCalendar;

namespace AcademicAdvising.Application.Students;

/// <summary>
/// Whether a type of result of a semester is published for a student (BR-PUB-01 and 02). Without a publication
/// it is hidden. A row for the student's own program says more than the row for every program, so it wins.
/// </summary>
public sealed class ResultVisibility(IEnumerable<GradePublication> publications, int? programId)
{
    private readonly Dictionary<(int, ResultType), bool> _published = publications
        .Where(p => p.ProgramId is null || p.ProgramId == programId)
        .GroupBy(p => (p.SemesterId, p.ResultType))
        .ToDictionary(g => g.Key, g => g.OrderBy(p => p.ProgramId is null).First().IsPublished);

    public bool IsPublished(int semesterId, ResultType type) => _published.GetValueOrDefault((semesterId, type));
}
