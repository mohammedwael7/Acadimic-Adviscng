namespace AcademicAdvisingProject.Models.SemesterAndRegistration
{
    public class RegistrationPeriod
    {
        public int PeriodId { get; set; }
        public int SemesterId { get; set; }
        public DateTime ScheduledOpenAt { get; set; }
        public DateTime ScheduledCloseAt { get; set; }
        public string State { get; set; }
        public string PeriodType { get; set; }
        public int? MinCredits { get; set; }
        public int? MaxCredits { get; set; }
        public int? MaxCourses { get; set; }
        public int? OpenedByUserId { get; set; }
        public DateTime CreatedAt { get; set; }

    }


}
