using AcademicAdvisingProject.Models.SemesterAndRegistration;

namespace AcademicAdvisingProject.Models.AcademicStanding
{
    public class AcademicWarning

    {
        public int WarningId { get; set; }
        public int StudentId { get; set; }
        public int SemesterId { get; set; }
        public int WarningNumber { get; set; }
        public int? RiskId { get; set; }
        public string ReasonCode { get; set; }
        public double? CgpaAtIssue { get; set; }
        public string Status { get; set; }
        public DateTime IssuedAt { get; set; }
        public int? IssuedByUserId { get; set; }
        public int? ResolvedSemesterId { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string? ResolutionNote { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

    }
}
