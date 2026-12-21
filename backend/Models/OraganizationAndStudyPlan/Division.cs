namespace AcademicAdvisingProject.Models.OraganizationAndStudyPlan
{
    public class Division
    {
        public int DivisionId { get; set; }
        public int Code { get; set; }
        public string NameAr { get; set; }
        public string? NameEn { get; set; }
        public bool IsActive { get; set; }
    
    }
    public class ProgramDivision : Division
    {
        public int ProgramId { get; set; }
        public int DivisionId { get; set; }
    }
}
