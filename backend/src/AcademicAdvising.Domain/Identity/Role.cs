namespace AcademicAdvising.Domain.Identity;

/// <summary>Declared in hierarchy order. The numbers are both <c>RoleId</c> and <c>RoleLevel</c>.</summary>
public enum RoleName
{
    Student = 1,
    AcademicAdvisor = 2,
    ProgramCoordinator = 3,
    Admin = 4,
}

/// <summary>One of the four fixed roles. The rows are seeded, so nothing creates roles at run time.</summary>
public sealed class Role
{
    private Role() { }

    public int RoleId { get; private set; }
    public RoleName RoleName { get; private set; }
    public byte RoleLevel { get; private set; }
    public string? Description { get; private set; }
}
