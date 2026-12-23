using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Organization;

public enum ProgramType
{
    Single,
    Double,
}

/// <summary>
/// A study program (table <c>Programs</c>, Art. 1). Its credit hours belong to its study plan version.
/// Named AcademicProgram because the API's entry class is already called Program.
/// </summary>
public sealed class AcademicProgram : IAuditable
{
    private readonly List<ProgramDivision> _divisions = [];

    private AcademicProgram() { }

    public AcademicProgram(int departmentId, string code, string nameAr, ProgramType programType, string? nameEn = null)
    {
        DepartmentId = departmentId;
        Code = Guard.Required(code, 20, nameof(Code));
        NameAr = Guard.Required(nameAr, 150, nameof(NameAr));
        NameEn = Guard.Optional(nameEn, 150, nameof(NameEn));
        ProgramType = programType;
    }

    public int ProgramId { get; private set; }
    public int DepartmentId { get; private set; }
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public string? NameEn { get; private set; }
    public ProgramType ProgramType { get; private set; }

    /// <summary>Only active programs can be chosen in streaming (Art. 11-3).</summary>
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public Department Department { get; private set; } = null!;
    public IReadOnlyCollection<ProgramDivision> Divisions => _divisions;

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
