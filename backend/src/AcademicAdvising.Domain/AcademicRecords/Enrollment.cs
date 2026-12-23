using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Domain.AcademicRecords;

public enum EnrollmentStatus
{
    Registered,
    Completed,
    Dropped,
    Deprived,
}

public enum EnrollmentMode
{
    Self,
    Assisted,
    Override,

    /// <summary>Credit for a course passed elsewhere. It has no offering.</summary>
    Exempted,
}

/// <summary>
/// A student in a course in a semester. This is the academic record itself, so each retake is a new row.
/// </summary>
public sealed class Enrollment : IAuditable
{
    private Enrollment() { }

    public int EnrollmentId { get; private set; }
    public int StudentId { get; private set; }
    public int CourseId { get; private set; }
    public int SemesterId { get; private set; }

    /// <summary>Null only for an exempted course.</summary>
    public int? OfferingId { get; private set; }

    /// <summary>Null for imported records.</summary>
    public int? RegistrationRequestItemId { get; private set; }

    public EnrollmentStatus Status { get; private set; }
    public string? GradeLetter { get; private set; }

    /// <summary>Snapshot, so a later catalog change does not alter old GPAs.</summary>
    public byte CreditHoursAtEnrollment { get; private set; }

    public EnrollmentMode RegistrationMode { get; private set; }
    public int RegisteredByUserId { get; private set; }
    public int? OverrideId { get; private set; }
    public decimal? PracticalScore { get; private set; }
    public decimal? FinalWrittenScore { get; private set; }
    public decimal? TotalScorePct { get; private set; }
    public decimal? GradePoints { get; private set; }

    /// <summary>Which attempt at this course it is (Art. 20-2).</summary>
    public byte AttemptNo { get; private set; }

    public DateTime? GradeEnteredAt { get; private set; }
    public string? SectionCode { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public Student Student { get; private set; } = null!;
    public Course Course { get; private set; } = null!;
    public Semester Semester { get; private set; } = null!;
    public CourseOffering? Offering { get; private set; }
    public GradeScale? Grade { get; private set; }

    /// <summary>Registers a student in an offered course.</summary>
    /// <param name="studentId">The student.</param>
    /// <param name="offering">Gives the course and semester, so they cannot disagree with the offering.</param>
    /// <param name="creditHours">The course's hours today.</param>
    /// <param name="attemptNo">1 for the first attempt.</param>
    /// <param name="registeredByUserId">Who registered it.</param>
    /// <param name="mode">Self, Assisted or Override.</param>
    /// <param name="requestItemId">The request item, or null for imported records.</param>
    /// <param name="overrideId">The exception used. Required in Override mode.</param>
    /// <param name="sectionCode">The section, for display.</param>
    public static Enrollment Register(
        int studentId, CourseOffering offering, byte creditHours, byte attemptNo, int registeredByUserId,
        EnrollmentMode mode = EnrollmentMode.Self, int? requestItemId = null, int? overrideId = null,
        string? sectionCode = null)
    {
        Guard.That(mode != EnrollmentMode.Exempted, Guard.InvalidValue, "Use Exempt for an exempted course.");
        Guard.That(mode != EnrollmentMode.Override || overrideId is not null, Guard.InvalidValue,
            "An override registration must name the override.");
        return new Enrollment
        {
            StudentId = studentId,
            CourseId = offering.CourseId,
            SemesterId = offering.SemesterId,
            OfferingId = offering.OfferingId,
            CreditHoursAtEnrollment = creditHours,
            AttemptNo = Guard.InRange<byte>(attemptNo, 1, byte.MaxValue, nameof(AttemptNo)),
            RegisteredByUserId = registeredByUserId,
            RegistrationMode = mode,
            RegistrationRequestItemId = requestItemId,
            OverrideId = overrideId,
            SectionCode = Guard.Optional(sectionCode, 10, nameof(SectionCode)),
        };
    }

    /// <summary>
    /// Records a course passed elsewhere. It starts as Registered and gets its grade through <see cref="Complete"/>.
    /// </summary>
    public static Enrollment Exempt(
        int studentId, int courseId, int semesterId, byte creditHours, int registeredByUserId) => new()
        {
            StudentId = studentId,
            CourseId = courseId,
            SemesterId = semesterId,
            CreditHoursAtEnrollment = creditHours,
            AttemptNo = 1,
            RegisteredByUserId = registeredByUserId,
            RegistrationMode = EnrollmentMode.Exempted,
        };

    /// <summary>
    /// Records the final result. The grade and points come from the grade calculator (T06), so this method
    /// only checks that they fit together.
    /// </summary>
    public void Complete(
        GradeScale grade, decimal gradePoints, decimal? totalScorePct, decimal? finalWrittenScore,
        decimal? practicalScore, DateTime now)
    {
        Guard.State(Status == EnrollmentStatus.Registered, Status, "record a result");
        Guard.That(grade.GradeLetter != GradeScale.Deprived, Guard.InvalidValue, "Use Deprive for a deprived student.");
        Status = EnrollmentStatus.Completed;
        SetResult(grade, gradePoints, now);
        TotalScorePct = Percentage(totalScorePct, nameof(TotalScorePct));
        FinalWrittenScore = Percentage(finalWrittenScore, nameof(FinalWrittenScore));
        PracticalScore = Percentage(practicalScore, nameof(PracticalScore));
    }

    /// <summary>Removes the course in the add/drop week. The row stays as history, without a grade.</summary>
    public void Drop()
    {
        Guard.State(Status == EnrollmentStatus.Registered, Status, "drop the course");
        Status = EnrollmentStatus.Dropped;
    }

    /// <summary>
    /// Takes a dropped course again in the same semester. A student has one row per course and semester, so the
    /// same row comes back. It is still the same attempt.
    /// </summary>
    public void RegisterAgain(
        byte creditHours, int registeredByUserId, EnrollmentMode mode, int requestItemId, int? overrideId)
    {
        Guard.State(Status == EnrollmentStatus.Dropped, Status, "register the course again");
        Guard.That(mode != EnrollmentMode.Exempted, Guard.InvalidValue, "Use Exempt for an exempted course.");
        Guard.That(mode != EnrollmentMode.Override || overrideId is not null, Guard.InvalidValue,
            "An override registration must name the override.");
        Status = EnrollmentStatus.Registered;
        CreditHoursAtEnrollment = creditHours;
        RegisteredByUserId = registeredByUserId;
        RegistrationMode = mode;
        RegistrationRequestItemId = requestItemId;
        OverrideId = overrideId;
    }

    /// <summary>Records a deprivation decision (Art. 17). It counts as a failure in the CGPA.</summary>
    public void Deprive(GradeScale deprivedGrade, DateTime now)
    {
        Guard.State(Status == EnrollmentStatus.Registered, Status, "deprive the student");
        Guard.That(deprivedGrade.GradeLetter == GradeScale.Deprived, Guard.InvalidValue,
            "Deprivation uses the deprived grade only.");
        Status = EnrollmentStatus.Deprived;
        SetResult(deprivedGrade, 0m, now);
    }

    private void SetResult(GradeScale grade, decimal gradePoints, DateTime now)
    {
        GradePoints = Guard.InRange(gradePoints, grade.MinPoints, grade.MaxPoints, nameof(GradePoints));
        GradeLetter = grade.GradeLetter;
        GradeEnteredAt = Guard.Utc(now, nameof(now));
    }

    private static decimal? Percentage(decimal? value, string field) =>
        value is null ? null : Guard.InRange(value.Value, 0m, 100m, field);
}
