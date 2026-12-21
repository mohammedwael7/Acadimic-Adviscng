namespace AcademicAdvisingProject.Models.CurriculumAndGraduationRequirements;

public class RequirementCategory
{
    
    public int CategoryId { get; set; }
    public required string Code { get; set; }
    public required string NameAr { get; set; }
    public string? NameEn { get; set; }
    public byte DisplayOrder { get; set; }
}
