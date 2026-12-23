namespace AcademicAdvising.Domain.Organization;

/// <summary>A Level 1 division: Mathematics or Science (Art. 8). Not a department or a program. Seeded.</summary>
public sealed class Division
{
    private Division() { }

    public int DivisionId { get; private set; }
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public string? NameEn { get; private set; }
    public bool IsActive { get; private set; } = true;
}
