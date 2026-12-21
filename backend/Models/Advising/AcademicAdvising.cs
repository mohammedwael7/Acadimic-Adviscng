namespace AcademicAdvisingProject.Models.Advising;

public class AcademicAdvising
{
    public int NoteId { get; set; }
    public int StudentId { get; set; }
    public int AdvisorId { get; set; }
    public int? MeetingId { get; set; }
    public string? NoteText { get; set; }
    public bool IsVisibleToStudent { get; set; }
    public DateTime CreatedAt { get; set; }
}
