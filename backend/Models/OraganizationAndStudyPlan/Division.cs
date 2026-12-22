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
    // جدول ربط بين Program و Division (many-to-many)، مش نوع من Division
    public class ProgramDivision
    {
        public int ProgramId { get; set; }
        public int DivisionId { get; set; }
    }
}
