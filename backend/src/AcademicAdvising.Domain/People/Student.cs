using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Organization;

namespace AcademicAdvising.Domain.People;

public enum StudentStatus
{
    Active,
    Suspended,
    Dismissed,
    Graduated,

    /// <summary>Enrollment in the college was cancelled (Art. 10).</summary>
    Cancelled,
}

public enum Gender
{
    Male,
    Female,
}

/// <summary>The student's academic file. The login account is <see cref="User"/>.</summary>
public sealed class Student : IAuditable
{
    private Student() { }

    public Student(
        User user, string nationalId, string studentNumber, int divisionId, int admissionSemesterId,
        Gender? gender = null, string? nationality = null)
    {
        Guard.That(user.HasRole(RoleName.Student), Guard.InvalidValue, "The account must have the Student role.");
        NationalId = Guard.Required(nationalId, 14, nameof(NationalId));
        Guard.That(NationalId.Length == 14 && NationalId.All(char.IsAsciiDigit), Guard.InvalidValue,
            "NationalId must be 14 digits.");
        User = user;
        StudentNumber = Guard.Required(studentNumber, 20, nameof(StudentNumber));
        DivisionId = divisionId;
        AdmissionSemesterId = admissionSemesterId;
        Gender = gender;
        Nationality = Guard.Optional(nationality, 50, nameof(Nationality));
    }

    public int StudentId { get; private set; }
    public int UserId { get; private set; }

    /// <summary>The student's login name. Sensitive personal data.</summary>
    public string NationalId { get; private set; } = null!;

    /// <summary>The student code, which is also the password. It never changes, so there is no setter.</summary>
    public string StudentNumber { get; private set; } = null!;

    /// <summary>The admission division. It does not change after streaming.</summary>
    public int DivisionId { get; private set; }

    public byte AcademicLevel { get; private set; } = 1;

    /// <summary>Null until streaming (Art. 11).</summary>
    public int? ProgramId { get; private set; }

    public int AdmissionSemesterId { get; private set; }
    public StudentStatus Status { get; private set; }
    public DateOnly? GraduationDate { get; private set; }
    public Gender? Gender { get; private set; }
    public string? Nationality { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public User User { get; private set; } = null!;
    public Division Division { get; private set; } = null!;
    public AcademicProgram? Program { get; private set; }
    public Semester AdmissionSemester { get; private set; } = null!;

    /// <summary>Records the streaming result. Changing a program later is a separate Phase 2 action (Art. 16).</summary>
    public void AssignProgram(int programId)
    {
        Guard.State(Status == StudentStatus.Active, Status, "assign a program");
        Guard.That(ProgramId is null, "ALREADY_STREAMED", "The student already has a program.");
        ProgramId = programId;
    }

    /// <summary>Called at semester close only (BR-LVL-06). A student moves up one level at a time.</summary>
    public void PromoteToNextLevel()
    {
        Guard.State(Status == StudentStatus.Active, Status, "promote the student");
        Guard.That(AcademicLevel < 4, "MAX_LEVEL", "The student is already in Level 4.");
        AcademicLevel++;
    }

    public void Graduate(DateOnly date)
    {
        Guard.State(Status == StudentStatus.Active, Status, "graduate the student");
        Status = StudentStatus.Graduated;
        GraduationDate = date;
    }
}
