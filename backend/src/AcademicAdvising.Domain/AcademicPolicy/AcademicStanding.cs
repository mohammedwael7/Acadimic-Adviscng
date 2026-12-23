namespace AcademicAdvising.Domain.AcademicPolicy;

public enum StandingCode
{
    Good,
    Warning,
    Probation,
}

/// <summary>A standing and the credit load it allows (Art. 14 and 22). Seeded.</summary>
public sealed class AcademicStanding
{
    private AcademicStanding() { }

    public StandingCode StandingCode { get; private set; }
    public string NameAr { get; private set; } = null!;
    public string NameEn { get; private set; } = null!;
    public decimal MinCgpa { get; private set; }
    public byte MaxCreditLoad { get; private set; }
    public byte MinCreditLoad { get; private set; }
    public bool IsActive { get; private set; } = true;
}
