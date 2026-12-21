namespace AcademicAdvisingProject.Models.OraganizationAndStudyPlan
{
    public class StudentStudyPlan

    {
        public int StudentStudyPlanId { get; set; }
        public int StudentId { get; set; }
        public int StudyPlanId { get; set; }

        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }


    }
}
