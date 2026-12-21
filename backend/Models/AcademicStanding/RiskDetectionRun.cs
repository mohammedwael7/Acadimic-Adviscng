using AcademicAdvisingProject.Models.SemesterAndRegistration;

namespace AcademicAdvisingProject.Models.AcademicStanding
{
    public class RiskDetectionRun
    {
        public int RunId { get; set; }
        public string TriggerType { get; set; }
        public int SemesterId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public int StudentsEvaluated { get; set; }
        public int RisksCreated { get; set; }
        public int RisksResolved { get; set; }  
    }
}
