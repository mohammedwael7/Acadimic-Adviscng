namespace AcademicAdvising.Domain.AcademicPolicy;

/// <summary>
/// One grade of Art. 20. Seeded. The key is the regulations' own Arabic symbol.
/// The symbol "من" (withdrawn) is left out on purpose: the faculty does not use withdrawal.
/// </summary>
public sealed class GradeScale
{
    public const string Failed = "ر";
    public const string Absent = "غ";
    public const string Deprived = "مح";

    private GradeScale() { }

    public string GradeLetter { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public decimal? MinPct { get; private set; }
    public decimal? MaxPct { get; private set; }
    public decimal MinPoints { get; private set; }
    public decimal MaxPoints { get; private set; }
    public bool IsPassing { get; private set; }
    public bool CountsInGpa { get; private set; } = true;
}
