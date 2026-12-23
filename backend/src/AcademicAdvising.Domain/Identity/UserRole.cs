namespace AcademicAdvising.Domain.Identity;

public sealed class UserRole
{
    private UserRole() { }

    internal UserRole(RoleName role, DateTime assignedAt)
    {
        RoleId = (int)role;
        AssignedAt = assignedAt;
    }

    public int UserId { get; private set; }
    public int RoleId { get; private set; }
    public DateTime AssignedAt { get; private set; }

    public Role Role { get; private set; } = null!;
}
