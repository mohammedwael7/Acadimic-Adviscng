using AcademicAdvisingProject.Models.SemesterAndRegistration;

namespace AcademicAdvisingProject.Models.AcademicStanding
{
    public class StudentSemesterSummary
    {
        public int SummaryId { get; set; }
        public int StudentId { get; set; }
        public int SemesterId { get; set; }
        public decimal? SemesterGpa { get; set; }
        public decimal? CumulativeGpa { get; set; }
        public int TermAttemptedCredits { get; set; }       
        public int TermEarnedCredits { get; set; }
        public int CumulativeEarnedCredits { get; set; }
        public string AcademicLevel { get; set; }
        public int CumulativeAttemptedCredits { get; set; }
        public string StandingCode { get; set; }    
        public DateTime CalculatedAt { get; set; }

    }
}
