namespace AcademicAdvisingProject.Models.Advising;

public class CourseRecommendationItem
{
    public int ItemId { get; set; }
    public int SetId { get; set; }
    public int CourseId { get; set; }
    public string? Kind { get; set; }
    public byte Priority { get; set; }
    public string? ReasonCode { get; set; }
    public string? ReasonText { get; set; }
    public string? ChangeType { get; set; }
}
