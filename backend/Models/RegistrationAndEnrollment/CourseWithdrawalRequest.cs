namespace AcademicAdvisingProject.Models.RegistrationAndEnrollment
{
    public class CourseWithdrawalRequest
    {
        public int WithdrawalId { get; set; }
        public int EnrollmentId { get; set; } //FK→Enrollments 
        public DateTime RequestedAt { get; set; } //SYSUTCDATETIME() 
        public string Reason { get; set; }
        public string? AdvisorOpinion { get; set; }
        public string Status { get; set; } //Default : 'Pending' 
        public string? DecisionRef { get; set; }
        public DateTime? DecidedAt { get; set; }
    }
}
