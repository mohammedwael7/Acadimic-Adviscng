using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Application.Registration;

/// <param name="Cgpa">From the last closed semester before this one. Null for a new student.</param>
/// <param name="Standing">From the same semester.</param>
public sealed record StudentStandingFacts(bool HasAdvisor, decimal? Cgpa, StandingCode? Standing);

public sealed record RegisteredCourse(
    int CourseId, string CourseCode, string TitleAr, byte CreditHours, string? InstructorName, string? SectionCode);

/// <summary>A student's results as the student may know them.</summary>
/// <param name="Passed">Courses with a published pass.</param>
/// <param name="Failed">Courses with a published failure. Some may have been passed later.</param>
/// <param name="Awaited">Courses taken before the semester that still have no published result.</param>
public sealed record KnownResults(IReadOnlySet<int> Passed, IReadOnlySet<int> Failed, IReadOnlySet<int> Awaited);

/// <summary>The questions that registration asks the database.</summary>
public interface IRegistrationReader
{
    /// <summary>The open periods with their semester, the earliest first. A null semester means all.</summary>
    Task<IReadOnlyList<RegistrationPeriod>> GetOpenPeriodsAsync(
        int? semesterId, DateTime now, CancellationToken cancellationToken = default);

    Task<Semester?> GetSemesterAsync(int semesterId, CancellationToken cancellationToken = default);

    /// <summary>The semester in progress, or null between two semesters.</summary>
    Task<Semester?> GetRunningSemesterAsync(CancellationToken cancellationToken = default);

    Task<StudentStandingFacts> GetStandingAsync(
        int studentId, Semester semester, CancellationToken cancellationToken = default);

    /// <summary>
    /// These courses and their prerequisites, with the hours of the student's plan and the offers of the semester.
    /// Unknown ids are left out.
    /// </summary>
    Task<IReadOnlyDictionary<int, CourseFacts>> GetCoursesAsync(
        int studentId, Semester semester, IReadOnlyCollection<int> courseIds, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<int>> GetFailedCourseIdsAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The student's results without the unpublished ones. A message such as "take it again" would tell the student
    /// about a failure before the faculty does (BR-PUB-02).
    /// </summary>
    Task<KnownResults> GetKnownResultsAsync(
        int studentId, int? programId, Semester semester, CancellationToken cancellationToken = default);

    /// <summary>The courses the student holds in the semester, with their hours. Dropped ones are left out.</summary>
    Task<IReadOnlyDictionary<int, byte>> GetRegisteredCreditsAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RegisteredCourse>> GetRegisteredCoursesAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The exceptions that can be used now, and the used ones that a registered course of the semester relies
    /// on. They can be changed and saved.
    /// </summary>
    Task<IReadOnlyList<RuleOverride>> GetOverridesAsync(
        int studentId, int semesterId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>
    /// The system's active plan together with the active improvement plan. Null when the system has no plan.
    /// </summary>
    Task<IReadOnlySet<int>?> GetSuggestedCourseIdsAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default);
}

/// <summary>What registration changes. Like every repository it never saves by itself.</summary>
public interface IRegistrationStore
{
    /// <summary>
    /// Lets one registration of the student run at a time, until the transaction ends. It comes before the
    /// offerings, always in this order, so that two transactions cannot wait for each other.
    /// </summary>
    Task LockStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lets one confirmation at a time count and take the seats of these courses. Without it two students would
    /// both see the last seat as free.
    /// </summary>
    Task LockOfferingsAsync(
        int semesterId, IReadOnlyCollection<int> courseIds, CancellationToken cancellationToken = default);

    /// <summary>The student a request is about, or null when there is no such request.</summary>
    Task<int?> GetStudentIdAsync(int requestId, CancellationToken cancellationToken = default);

    /// <summary>Loads the request with its courses, results, semester and period.</summary>
    Task<RegistrationRequest?> GetAsync(int requestId, CancellationToken cancellationToken = default);

    Task<int?> GetDraftIdAsync(int studentId, int semesterId, CancellationToken cancellationToken = default);

    /// <summary>The version the client must send back with its next change.</summary>
    byte[] VersionOf(RegistrationRequest request);

    /// <summary>Gives the request a new version on the next save, even if only its courses changed.</summary>
    void MarkChanged(RegistrationRequest request);

    /// <summary>All rows of the student in the semester, the dropped ones too.</summary>
    Task<IReadOnlyList<Enrollment>> GetEnrollmentsAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseOffering>> GetOfferingsAsync(
        int semesterId, IReadOnlyCollection<int> courseIds, CancellationToken cancellationToken = default);

    /// <summary>How often the student took each course before. A course that was never taken is left out.</summary>
    Task<IReadOnlyDictionary<int, int>> CountAttemptsAsync(
        int studentId, IReadOnlyCollection<int> courseIds, CancellationToken cancellationToken = default);

    /// <summary>A period that can be changed and saved.</summary>
    Task<RegistrationPeriod?> GetPeriodAsync(int periodId, CancellationToken cancellationToken = default);

    void Add(RegistrationPeriod period);

    void Add(AuditLog entry);

    void Add(Notification notification);
}
