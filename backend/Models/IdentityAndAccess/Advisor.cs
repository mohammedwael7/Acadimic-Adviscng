namespace AcademicAdvisingProject.Models.IdentityAndAccess
{
    public class Advisor
    {
        public int AdvisorId { get; set; }
        public int UserId { get; set; }
        public int DepartmentId { get; set; }
        public string? AcademicTitle { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

    }
}
