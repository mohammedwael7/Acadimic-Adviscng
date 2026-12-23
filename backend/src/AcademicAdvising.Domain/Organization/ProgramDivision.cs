namespace AcademicAdvising.Domain.Organization;

/// <summary>Says that students of a division may choose a program in streaming (Art. 11-4). Seeded.</summary>
public sealed class ProgramDivision
{
    private ProgramDivision() { }

    public int DivisionId { get; private set; }
    public int ProgramId { get; private set; }

    public Division Division { get; private set; } = null!;
    public AcademicProgram Program { get; private set; } = null!;
}
