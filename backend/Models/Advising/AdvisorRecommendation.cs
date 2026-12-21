namespace AcademicAdvisingProject.Models.Advising;

public class AdvisorRecommendation
{
    public int RecommendationId { get; set; }
    public int StudentId { get; set; }
    public int AdvisorId { get; set; }
    public int? MeetingId { get; set; }
    public int SemesterId { get; set; }
    public string? RecommendationType { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
