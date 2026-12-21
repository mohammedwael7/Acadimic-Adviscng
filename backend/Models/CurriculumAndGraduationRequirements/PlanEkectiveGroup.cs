namespace AcademicAdvisingProject.Models.CurriculumAndGraduationRequirements;

public class PlanEkectiveGroup
{
    public int ElectiveGroupId { get; set; }
    public int StudyPlanId { get; set; }
    public required string NameAr { get; set; }
    public byte RequiredCredits { get; set; }
    public byte? RequiredCourses { get; set; }


}
