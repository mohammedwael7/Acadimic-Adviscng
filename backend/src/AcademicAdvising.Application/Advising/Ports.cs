using AcademicAdvising.Domain.Advising;

namespace AcademicAdvising.Application.Advising;

/// <summary>Which meetings to list. The user ids come from the token, never from the request.</summary>
/// <param name="StudentId">Only this student.</param>
/// <param name="AdvisorUserId">Only what this advisor handles for students who are still theirs.</param>
/// <param name="Status">Only this status.</param>
/// <param name="From">Only meetings at this time or later. Null adds those without a time.</param>
public sealed record MeetingFilter(
    int? StudentId, int? AdvisorUserId, MeetingStatus? Status, DateTime? From = null);

/// <param name="StudentId">Whose notes.</param>
/// <param name="VisibleToStudentOnly">Leaves the advisor's private notes out.</param>
/// <param name="MeetingId">Only the notes of this meeting.</param>
public sealed record NoteFilter(int StudentId, bool VisibleToStudentOnly, int? MeetingId);

public interface IMeetingRepository
{
    /// <summary>
    /// Loads the meeting with its student and advisor, and keeps other requests from changing it until the
    /// transaction ends. Without it, a cancellation and a new time sent together would both succeed.
    /// </summary>
    Task<AdvisingMeeting?> GetForUpdateAsync(int meetingId, CancellationToken cancellationToken = default);

    Task<FoundMeeting?> FindAsync(int meetingId, CancellationToken cancellationToken = default);

    /// <summary>Scheduled meetings alone are listed nearest first. Any other list starts with the newest.</summary>
    Task<AdvisingPage<MeetingView>> ListAsync(
        MeetingFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>The user ids of both sides, or null when the student has no active advisor now.</summary>
    Task<MeetingSides?> GetCurrentSidesAsync(int studentId, CancellationToken cancellationToken = default);

    Task<bool> IsRiskOfStudentAsync(long riskId, int studentId, CancellationToken cancellationToken = default);

    /// <summary>The semester in progress, if there is one.</summary>
    Task<int?> GetCurrentSemesterIdAsync(CancellationToken cancellationToken = default);

    void Add(AdvisingMeeting meeting);

    /// <summary>Keeps the old time of a moved meeting, because the row holds the new one only.</summary>
    void AuditMove(AdvisingMeeting meeting, DateTime previousTime, string? previousLocation);
}

/// <summary>A meeting, with what the access check needs and the client does not.</summary>
public sealed record FoundMeeting(MeetingView Meeting, int AdvisorUserId);

public sealed record MeetingSides(int AdvisorId, int AdvisorUserId, int StudentUserId);

public interface IAdvisingNoteRepository
{
    /// <summary>Newest first.</summary>
    Task<AdvisingPage<NoteView>> ListAsync(
        NoteFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    void Add(AdvisingNote note);
}

public enum MeetingEvent
{
    Requested,
    Scheduled,
    Rescheduled,

    /// <summary>The advisor refused a request that had no time yet.</summary>
    Rejected,
    Cancelled,
}

/// <summary>Tells the other side. The message is saved together with the change, or not at all.</summary>
public interface IMeetingNotifier
{
    Task NotifyAsync(
        int userId, MeetingEvent meetingEvent, AdvisingMeeting meeting, CancellationToken cancellationToken = default);
}
