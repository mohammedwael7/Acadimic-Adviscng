using Microsoft.Identity.Client.NativeInterop;

namespace AcademicAdvisingProject.Models.OraganizationAndStudyPlan
{
    public class Departments

    {
        public int DepartmentId { get; set; }
        public int Code { get; set; }
        public string NameAr { get; set; }
        public string? NameEn { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt    { get; set; }
    }
}

