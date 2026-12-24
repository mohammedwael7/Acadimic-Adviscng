namespace AcademicAdvisingProject.Models.OraganizationAndStudyPlan
{
    public class Programs    
    {
        public int ProgramId { get; set; }
        public int Code { get; set; }
        public string NameAr { get; set; }
        public string? NameEn { get; set; }
        public string programType{ get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

    }
}
