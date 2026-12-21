using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using AcademicAdvisingProject.Models.AuditedEntity;
namespace AcademicAdvisingProject.Models.CurriculumAndGraduationRequirements;

public class StudyPlan : AuditLog
{
    public int StudyPlanId { get; set; }
    public int ProgramId { get; set; }
    public int? DivisionId { get; set; }
    public int? PlanNameId { get; set; }
    public DateOnly EffectiveFromSemester { get; set; }
    public DateOnly? EffectiveToSemester { get; set; }
    public int? VersionNo { get; set; }
    public int? RegulationSetId { get; set; }
    public string Status { get; set; }
    public short TotalRequiredCredits { get; set; }



}
