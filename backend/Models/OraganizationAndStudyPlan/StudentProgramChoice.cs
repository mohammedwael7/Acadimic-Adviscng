namespace AcademicAdvisingProject.Models.OraganizationAndStudyPlan
{
    public class StudentProgramChoice
    {
        public int ChoiceId { get; set; }
        public int StudentId { get; set; }
        public int ProgramId { get; set; }
        public short PreferenceOrder { get; set; }
        public int Outcome { get; set; }
        public DateTime? decidedAt { get; set; }

    }
}
