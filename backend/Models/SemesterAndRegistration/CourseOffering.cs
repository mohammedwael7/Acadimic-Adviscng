namespace AcademicAdvisingProject.Models.SemesterAndRegistration
{
    public class CourseOffering
    {
        public int OfferingId { get; set; }
        public int CourseId { get; set; }
        public int SemesterId { get; set; }
        public int? PlannedSession { get; set; }
        public int? Capacity { get; set; }
        public bool IsActive { get; set; }
        public bool SummaryOnlyForRetake { get; set; }

    }
    
    
}
