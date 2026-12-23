using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Domain.Registration;

public enum RequestMode
{
    Self,

    /// <summary>Someone registers on the student's behalf, with a reason.</summary>
    Assisted,
}

public enum RequestStatus
{
    Draft,
    Confirmed,
    Cancelled,
}

/// <summary>
/// A student's registration for one semester: Draft, then Confirmed or Cancelled. No advisor approval (DEC-06).
/// Checking the academic rules is the job of the Rules Engine, before <see cref="Confirm"/>.
/// </summary>
public sealed class RegistrationRequest : IAuditable
{
    private readonly List<RegistrationRequestItem> _items = [];
    private readonly List<RegistrationValidationResult> _validationResults = [];

    private RegistrationRequest() { }

    public int RequestId { get; private set; }
    public int StudentId { get; private set; }
    public int SemesterId { get; private set; }
    public int PeriodId { get; private set; }
    public RequestMode Mode { get; private set; }

    /// <summary>Who really did it. In Self mode it is the student's own account.</summary>
    public int ActingUserId { get; private set; }

    public DateTime? ConfirmedAt { get; private set; }
    public string? AssistReason { get; private set; }
    public RequestStatus Status { get; private set; }
    public byte? TotalCreditsAtSubmission { get; private set; }
    public decimal? CgpaAtSubmission { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public Student Student { get; private set; } = null!;
    public Semester Semester { get; private set; } = null!;
    public RegistrationPeriod Period { get; private set; } = null!;
    public IReadOnlyCollection<RegistrationRequestItem> Items => _items;
    public IReadOnlyCollection<RegistrationValidationResult> ValidationResults => _validationResults;

    public static RegistrationRequest StartSelf(int studentId, int semesterId, int periodId, int studentUserId) => new()
    {
        StudentId = studentId,
        SemesterId = semesterId,
        PeriodId = periodId,
        ActingUserId = studentUserId,
    };

    public static RegistrationRequest StartAssisted(
        int studentId, int semesterId, int periodId, int actingUserId, string assistReason) => new()
        {
            StudentId = studentId,
            SemesterId = semesterId,
            PeriodId = periodId,
            Mode = RequestMode.Assisted,
            ActingUserId = actingUserId,
            AssistReason = Guard.Required(assistReason, 300, nameof(AssistReason)),
        };

    /// <summary>
    /// Another person continues the draft, and from now on answers for it. The student's own account needs no
    /// reason, anybody else does.
    /// </summary>
    public void HandOver(int actingUserId, string? assistReason)
    {
        EnsureDraft("hand over the request");
        AssistReason = assistReason is null ? null : Guard.Required(assistReason, 300, nameof(AssistReason));
        Mode = assistReason is null ? RequestMode.Self : RequestMode.Assisted;
        ActingUserId = actingUserId;
    }

    /// <param name="courseId">The course to add.</param>
    /// <param name="sourceRecItemId">Set when the course comes from the recommended plan button.</param>
    public RegistrationRequestItem AddCourse(int courseId, int? sourceRecItemId = null)
    {
        EnsureDraft("add a course");
        Guard.That(_items.All(i => i.CourseId != courseId), "DUPLICATE", "The course is already in the request.");
        var item = new RegistrationRequestItem(courseId, sourceRecItemId);
        _items.Add(item);
        _validationResults.Clear();
        return item;
    }

    public void RemoveCourse(int courseId)
    {
        EnsureDraft("remove a course");
        var item = _items.Find(i => i.CourseId == courseId)
            ?? throw new DomainException("ITEM_NOT_FOUND", "The course is not in the request.");
        _validationResults.Clear();
        _items.Remove(item);
    }

    /// <summary>Replaces the results of the previous check.</summary>
    public void RecordValidation(IEnumerable<RegistrationValidationResult> results)
    {
        EnsureDraft("validate");
        _validationResults.Clear();
        _validationResults.AddRange(results);
    }

    /// <summary>Confirms the request and keeps a snapshot of its hours and the CGPA at that moment.</summary>
    public void Confirm(byte totalCredits, decimal? cgpa, DateTime now)
    {
        EnsureDraft("confirm");
        Guard.That(_items.Count > 0, "EMPTY_REQUEST", "The request has no courses.");
        Guard.That(_validationResults.Count > 0, "NOT_VALIDATED", "The request must be validated before it is confirmed.");
        Guard.That(_validationResults.All(r => r.Severity != ValidationSeverity.Fail), "RULES_FAILED",
            "The request breaks at least one academic rule.");
        TotalCreditsAtSubmission = totalCredits;
        CgpaAtSubmission = cgpa;
        ConfirmedAt = Guard.Utc(now, nameof(now));
        Status = RequestStatus.Confirmed;
    }

    public void Cancel()
    {
        EnsureDraft("cancel");
        Status = RequestStatus.Cancelled;
    }

    private void EnsureDraft(string action) => Guard.State(Status == RequestStatus.Draft, Status, action);
}
