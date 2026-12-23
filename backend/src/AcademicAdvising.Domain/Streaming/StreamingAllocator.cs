namespace AcademicAdvising.Domain.Streaming;

/// <param name="StudentId">The student.</param>
/// <param name="Cgpa">The official CGPA after the summer semester.</param>
/// <param name="ProgramIds">The chosen programs, the most wanted first.</param>
public sealed record StreamingApplicant(int StudentId, decimal Cgpa, IReadOnlyList<int> ProgramIds);

public enum PlacementKind
{
    Assigned,

    /// <summary>More students with the same CGPA than seats left. The faculty decides (DEC-21, DEC-24).</summary>
    Tied,

    /// <summary>No chosen program had a seat (DEC-21).</summary>
    Exhausted,
}

/// <param name="StudentId">The student.</param>
/// <param name="Kind">What happened.</param>
/// <param name="ProgramId">The program assigned or tied for. Null when the choices are used up.</param>
public sealed record StreamingPlacement(int StudentId, PlacementKind Kind, int? ProgramId);

/// <summary>
/// Distributes students over programs by preference, then CGPA, then capacity (Art. 11-3, DEC-15). All first
/// preferences are settled before any second one, so a preference is worth more than a CGPA. The result does
/// not depend on the order of the applicants.
/// </summary>
public static class StreamingAllocator
{
    /// <param name="applicants">Eligible students only, each one once.</param>
    /// <param name="seats">The free seats of each program. A program that is missing has none.</param>
    public static IReadOnlyList<StreamingPlacement> Allocate(
        IEnumerable<StreamingApplicant> applicants, IReadOnlyDictionary<int, int> seats)
    {
        var free = seats.ToDictionary();
        var waiting = applicants.ToList();
        var placements = new List<StreamingPlacement>();
        for (var preference = 0; waiting.Count > 0; preference++)
        {
            placements.AddRange(waiting.Where(a => a.ProgramIds.Count <= preference)
                .Select(a => new StreamingPlacement(a.StudentId, PlacementKind.Exhausted, null)));
            waiting.RemoveAll(a => a.ProgramIds.Count <= preference);

            var settled = waiting.GroupBy(a => a.ProgramIds[preference])
                .SelectMany(group => Settle(group.Key, group, free)).ToList();
            placements.AddRange(settled);
            var done = settled.Select(p => p.StudentId).ToHashSet();
            waiting.RemoveAll(a => done.Contains(a.StudentId));
        }

        return placements;
    }

    /// <summary>Settles one program for one preference. Whoever is not in the answer tries the next preference.</summary>
    private static IEnumerable<StreamingPlacement> Settle(
        int programId, IEnumerable<StreamingApplicant> applicants, Dictionary<int, int> free)
    {
        var left = free.GetValueOrDefault(programId);
        foreach (var equals in applicants.GroupBy(a => a.Cgpa).OrderByDescending(g => g.Key))
        {
            if (left == 0)
            {
                break;
            }

            var students = equals.ToList();
            var kind = students.Count <= left ? PlacementKind.Assigned : PlacementKind.Tied;

            // The disputed seats stay reserved, so nobody else can take them.
            left = kind == PlacementKind.Assigned ? left - students.Count : 0;
            foreach (var student in students)
            {
                yield return new(student.StudentId, kind, programId);
            }
        }

        free[programId] = left;
    }
}
