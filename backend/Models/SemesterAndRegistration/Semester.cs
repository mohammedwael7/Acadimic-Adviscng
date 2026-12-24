namespace AcademicAdvisingProject.Models.SemesterAndRegistration
{
    public class Semester
    {
        public int SemesterId { get; set; }
        public string Term { get; set; }
        public string Status { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public bool ResultsLocked { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
    
}
