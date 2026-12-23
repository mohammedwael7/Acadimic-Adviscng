using AcademicAdvising.Application.Common.Results;

namespace AcademicAdvising.Application.Catalog;

/// <summary>Reads the catalog. It only reads, so it answers the views themselves instead of entities.</summary>
public interface ICatalogRepository
{
    Task<IReadOnlyList<ReferenceItem>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReferenceItem>> GetDivisionsAsync(CancellationToken cancellationToken = default);

    /// <summary>The active programs, or only those that students of the division may choose (Art. 11-4).</summary>
    Task<IReadOnlyList<ProgramItem>> GetProgramsAsync(int? divisionId, CancellationToken cancellationToken = default);

    Task<Paged<CourseItem>> SearchCoursesAsync(SearchCourses search, CancellationToken cancellationToken = default);

    /// <summary>Also finds a course that is no longer active, because old records link to it.</summary>
    /// <param name="courseId">The course.</param>
    /// <param name="studentId">Whose plan gives the hours and prerequisites. Null leaves those of the catalog.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<CourseDetails?> GetCourseAsync(
        int courseId, int? studentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OfferingItem>> GetOfferingsAsync(int semesterId, CancellationToken cancellationToken = default);

    /// <summary>The plans among these ids that are not drafts.</summary>
    Task<IReadOnlyList<StudyPlanView>> GetStudyPlansAsync(
        IReadOnlyCollection<int> studyPlanIds, CancellationToken cancellationToken = default);
}
