using System.Data;

namespace AcademicAdvisingProject.Models.SemesterAndRegistration
{
    public class AcademicRules
    {
        public int RuleId { get; set; }
        public string RuleCode { get; set; }
        public int? ProgramId { get; set; }
        public int? EffectiveFromSemesterId { get; set; }
        public string ValueType { get; set; }
        public string RuleValue { get; set; }
        public string? Description { get; set; }
        public string? SourceRef { get; set; }
        public bool IsOfficial { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }


    }
}


