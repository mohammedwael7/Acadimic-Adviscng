using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Organization;

namespace AcademicAdvising.Domain.People;

public sealed class Advisor : IAuditable
{
    private Advisor() { }

    public Advisor(User user, int departmentId, string? academicTitle = null)
    {
        Guard.That(user.HasRole(RoleName.AcademicAdvisor), Guard.InvalidValue,
            "The account must have the AcademicAdvisor role.");
        User = user;
        DepartmentId = departmentId;
        AcademicTitle = Guard.Optional(academicTitle, 50, nameof(AcademicTitle));
    }

    public int AdvisorId { get; private set; }
    public int UserId { get; private set; }
    public int DepartmentId { get; private set; }
    public string? AcademicTitle { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? OfficeHours { get; private set; }
    public string? OfficeLocation { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public User User { get; private set; } = null!;
    public Department Department { get; private set; } = null!;

    public void UpdateOffice(string? officeHours, string? officeLocation)
    {
        OfficeHours = Guard.Optional(officeHours, 200, nameof(OfficeHours));
        OfficeLocation = Guard.Optional(officeLocation, 100, nameof(OfficeLocation));
    }

    public void Deactivate() => IsActive = false;
}
