namespace AcademicAdvisingProject.Models.IdentityAndAccess
{
    public class User
    {
        public int UserId {  get; set; }
        public string Email { get; set; }
        protected string PasswordHash { get; set; }
        public string FullNameAr {  get; set; }
        public string? FullNameEn {  get; set; }
        public string? PhoneNumber { get; set; }
        public DateTime? EmailVerifiedAt { get; set; }
        public bool NotifyByEmail { get; set; }
        public bool MustChangePassword { get; set; }

        public short FailedLoginCount {  get; set; }
        public DateTime? LockedUntil { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

    }
}
