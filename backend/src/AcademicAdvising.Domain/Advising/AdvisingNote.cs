using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Advising;

/// <summary>An advisor's note. It cannot be edited: a correction is a new note.</summary>
public sealed class AdvisingNote : ICreatedAt, IAppendOnly
{
    private AdvisingNote() { }

    public AdvisingNote(int studentId, int advisorId, string noteText, bool isVisibleToStudent, int? meetingId = null)
    {
        StudentId = studentId;
        AdvisorId = advisorId;
        NoteText = Guard.Required(noteText, int.MaxValue, nameof(NoteText));
        IsVisibleToStudent = isVisibleToStudent;
        MeetingId = meetingId;
    }

    public int NoteId { get; private set; }
    public int StudentId { get; private set; }
    public int AdvisorId { get; private set; }
    public int? MeetingId { get; private set; }
    public string NoteText { get; private set; } = null!;
    public bool IsVisibleToStudent { get; private set; }
    public DateTime CreatedAt { get; private set; }
}
