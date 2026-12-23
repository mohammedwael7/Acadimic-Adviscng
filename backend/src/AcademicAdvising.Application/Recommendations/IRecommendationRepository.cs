using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Recommendations;

namespace AcademicAdvising.Application.Recommendations;

/// <summary>A student's results as the student may know them.</summary>
/// <param name="Passed">Courses with a published pass.</param>
/// <param name="Failed">Courses with a published failure. Some may have been passed later.</param>
/// <param name="Awaited">Courses taken before the semester that still have no published result.</param>
public sealed record KnownResults(IReadOnlySet<int> Passed, IReadOnlySet<int> Failed, IReadOnlySet<int> Awaited);

/// <summary>What the system's plan needs besides the facts of the registration. It never saves by itself.</summary>
public interface IRecommendationRepository
{
    /// <summary>The first semester that did not start yet, or null.</summary>
    Task<Semester?> GetNextSemesterAsync(CancellationToken cancellationToken = default);

    /// <summary>The term, 1 or 2, of the courses in the student's plans that have one.</summary>
    Task<IReadOnlyDictionary<int, byte>> GetCourseTermsAsync(
        int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The student's results without the unpublished ones. A suggestion such as "take it again" would tell the
    /// student about a failure before the faculty does (BR-PUB-02).
    /// </summary>
    Task<KnownResults> GetKnownResultsAsync(
        int studentId, int? programId, Semester semester, CancellationToken cancellationToken = default);

    /// <summary>The active set with its courses, or null. It can be changed and saved.</summary>
    Task<CourseRecommendationSet?> GetActiveAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default);

    void Add(CourseRecommendationSet set);
}
