using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;

namespace AcademicAdvising.Application.Common.Persistence;

// One repository per aggregate, with the questions the use cases ask. Each feature thread adds its own.

public interface IUserRepository
{
    /// <summary>Loads the user with their roles. The email comparison ignores case.</summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    void Add(User user);
}

public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>Loads the student with the login account and its roles.</summary>
    Task<Student?> GetByNationalIdAsync(string nationalId, CancellationToken cancellationToken = default);

    void Add(Student student);
}

public interface IRegistrationRequestRepository
{
    /// <summary>Loads the student's only draft for the semester, with its items and validation results.</summary>
    Task<RegistrationRequest?> GetDraftAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default);

    void Add(RegistrationRequest request);

    /// <summary>Deletes a draft with its items and results. A confirmed request is history and is refused.</summary>
    void DeleteDraft(RegistrationRequest request);
}

public interface IEnrollmentRepository
{
    /// <summary>The courses the student has completed with a passing grade, in any semester.</summary>
    Task<IReadOnlySet<int>> GetPassedCourseIdsAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>How many registered or graded students hold a seat in the offering.</summary>
    Task<int> CountSeatsTakenAsync(int offeringId, CancellationToken cancellationToken = default);

    void Add(Enrollment enrollment);
}

public interface IAcademicRuleRepository
{
    /// <summary>
    /// The active rules of the whole faculty plus those of the program. Choosing between them is the Rules
    /// Engine's job.
    /// </summary>
    Task<IReadOnlyList<AcademicRule>> GetActiveAsync(int? programId, CancellationToken cancellationToken = default);
}
