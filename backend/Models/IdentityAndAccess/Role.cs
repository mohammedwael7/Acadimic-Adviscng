namespace AcademicAdvisingProject.Models.IdentityAndAccess
{
    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public short RoleLevel { get; set; }
        public string? Description { get; set; }


    }
    public class UserRole:Role
    {
        public int UserId { get; set; }
        public DateTime AssinedAt { get; set; }
    }
    
}
