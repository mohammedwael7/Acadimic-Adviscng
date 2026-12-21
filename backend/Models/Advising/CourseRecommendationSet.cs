namespace AcademicAdvisingProject.Models.Advising;

public class CourseRecommendationSet
{
    public int SetId { get; set; }
    public int StudentId { get; set; }
    public int SemesterId { get; set; }
    public string SourceType { get; set; }
    public int CreatedByUserId { get; set; }
    public int? BasedOnSetId { get; set; }
    public string? Rationale { get; set; }
    public  string Status { get; set; }
    public DateTime? GeneratedAt { get; set; }
}
