using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Recommendations;

namespace AcademicAdvising.Application.Recommendations;

/// <summary>What the system's plan needs besides the facts of the registration. It never saves by itself.</summary>
public interface IRecommendationRepository
{
    /// <summary>The first semester that did not start yet, or null.</summary>
    Task<Semester?> GetNextSemesterAsync(CancellationToken cancellationToken = default);

    /// <summary>The term, 1 or 2, of the courses in the student's plans that have one.</summary>
    Task<IReadOnlyDictionary<int, byte>> GetCourseTermsAsync(
        int studentId, CancellationToken cancellationToken = default);

    /// <summary>The active set with its courses, or null. It can be changed and saved.</summary>
    Task<CourseRecommendationSet?> GetActiveAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default);

    void Add(CourseRecommendationSet set);
}
