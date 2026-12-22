using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Organization;

/// <summary>One of the six scientific departments (Art. 1). Seeded.</summary>
public sealed class Department : IAuditable
{
    private Department() { }

    public Department(string code, string nameAr, string? nameEn = null)
    {
        Code = Guard.Required(code, 20, nameof(Code));
        NameAr = Guard.Required(nameAr, 150, nameof(NameAr));
        NameEn = Guard.Optional(nameEn, 150, nameof(NameEn));
    }

    public int DepartmentId { get; private set; }
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public string? NameEn { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
}
