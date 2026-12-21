namespace AcademicAdvisingProject.Models.Advising;

public class AdvisingMeeting
{
    public int MeetingId { get; set; }
    public int StudentId { get; set; }
    public int AdvisorId { get; set; }
    public int? SemesterId { get; set; }
    public int RequestByUserId { get; set; }
    public string Topic { get; set; }
    public long? RiskId { get; set; }
    public  string? CancelledReason { get; set; }
    public  string Status { get; set; }
    public string? Location { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
