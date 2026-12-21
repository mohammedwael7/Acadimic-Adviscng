namespace AcademicAdvisingProject.Models.AcademicStandingAndRisksandImprovementPlans
{
    public class RegistrationRequest
    {
        public int RequestId { get; set; }
        public int StudentId { get; set; } //FK→Students 
        public int SemesterId { get; set; } //FK→Semesters 
        public int PeriodId { get; set; }   //FK→RegistrationPeriods
        public string Mode { get; set; }  // Default 'Self'
        public int ActingUserId { get; set; } //FK→Users 
        public DateTime? ConfirmedAt { get; set; }
        public string? AssistReason {  get; set; }
        public string Status { get; set; } // 'Draft'
        public short? TotalCreditsAtSubmission { get; set; }
        public decimal? CgpaAtSubmission { get; set; }
        public DateTime CreatedAt { get; set; } //Default : SYSUTCDATETIME()
        public DateTime? UpdatedAt { get; set; }
    }
}
