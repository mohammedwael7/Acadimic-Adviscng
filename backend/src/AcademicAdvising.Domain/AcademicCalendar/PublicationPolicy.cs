namespace AcademicAdvising.Domain.AcademicCalendar;

/// <summary>Which results may be visible together.</summary>
public static class PublicationPolicy
{
    /// <summary>
    /// Whether an average is visible to somebody whose final results are still hidden. The average would then
    /// reveal them. The row of a program wins over the row for every program.
    /// </summary>
    /// <param name="semester">All the publications of one semester.</param>
    public static bool RevealsHiddenResults(IReadOnlyCollection<GradePublication> semester)
    {
        return semester.Select(p => p.ProgramId).Append(null).Distinct().Any(program =>
            (IsPublished(ResultType.SemesterGpa, program) || IsPublished(ResultType.CumulativeGpa, program))
                && !IsPublished(ResultType.Final, program));

        bool IsPublished(ResultType type, int? program) =>
            (Row(type, program) ?? Row(type, null))?.IsPublished ?? false;

        GradePublication? Row(ResultType type, int? program) =>
            semester.SingleOrDefault(p => p.ResultType == type && p.ProgramId == program);
    }
}
