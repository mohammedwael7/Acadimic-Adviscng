namespace AcademicAdvising.Domain.Curriculum;

/// <summary>A graduation requirement category: UNIV, COLL, MAJOR, ELECT or GRADPROJ. Seeded.</summary>
public sealed class RequirementCategory
{
    private RequirementCategory() { }

    public int CategoryId { get; private set; }
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public string NameEn { get; private set; } = null!;
    public byte DisplayOrder { get; private set; }
}
