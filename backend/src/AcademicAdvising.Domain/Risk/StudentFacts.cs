using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;

namespace AcademicAdvising.Domain.Risk;

/// <summary>
/// What the risk check knows about one student. It holds published results only: a risk shows its reason to the
/// student, so a check of anything else would reveal a result before its time (BR-PUB-02).
/// </summary>
/// <param name="StudentId">The student.</param>
/// <param name="Semesters">The published semester figures, oldest first.</param>
/// <param name="Attempts">The courses the student has taken or is taking, without dropped ones.</param>
/// <param name="ActiveWarnings">The numbers of the active warnings the student may see.</param>
/// <param name="TermCourses">The required courses that the plan puts in this level and term.</param>
public sealed record StudentFacts(
    int StudentId, IReadOnlyList<SemesterFact> Semesters, IReadOnlyList<CourseAttempt> Attempts,
    IReadOnlyList<byte> ActiveWarnings, IReadOnlyList<PlannedCourse> TermCourses);

/// <param name="Term">The term.</param>
/// <param name="CumulativeGpa">The CGPA after it. Null without a counted course.</param>
/// <param name="Level">The level after it.</param>
/// <param name="Standing">The standing after it.</param>
/// <param name="FollowsPrevious">False when a semester between this one and the one before it is not published.</param>
public sealed record SemesterFact(
    Term Term, decimal? CumulativeGpa, byte Level, StandingCode Standing, bool FollowsPrevious = true);

public enum AttemptOutcome
{
    /// <summary>Still running, or its result is not published yet.</summary>
    Pending,
    Passed,
    Failed,
}

public sealed record CourseName(int CourseId, string Code, string TitleAr)
{
    public override string ToString() => $"{Code} {TitleAr}";
}

public sealed record CourseAttempt(CourseName Course, AttemptOutcome Outcome);

/// <param name="Course">The course.</param>
/// <param name="Prerequisites">What the plan asks for: one course of every group.</param>
public sealed record PlannedCourse(CourseName Course, IReadOnlyList<IReadOnlyList<CourseName>> Prerequisites);
