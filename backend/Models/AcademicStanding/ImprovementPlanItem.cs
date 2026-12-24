namespace AcademicAdvisingProject.Models.AcademicStanding
{
    public class ImprovementPlanItem
    {
        public int PlanItemId { get; set; }
        public int ImprovementPlanId { get; set; }
        public string ActionType { get; set; }
        public int? CourseId { get; set; }
        public int? TargetSemesterId { get; set; }
        public string ReasonText { get; set; }
        public string? ChangeType { get; set; }

    }
}
