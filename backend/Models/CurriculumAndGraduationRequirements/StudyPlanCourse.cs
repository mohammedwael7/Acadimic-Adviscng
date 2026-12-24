namespace AcademicAdvisingProject.Models.CurriculumAndGraduationRequirements;

public class StudyPlanCourse
{
    public int StudyPlanId { get; set; }
    public int CourseId { get; set; }
    public int CategoryId { get; set; }
    public bool IsRequired { get; set; }
    public int? ElectiveGroupId { get; set; }
    public byte? RecommendedLevel { get; set; }
    public byte? RecommendedTerm { get; set; }
     

    
}
