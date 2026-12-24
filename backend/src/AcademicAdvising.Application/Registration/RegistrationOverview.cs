using AcademicAdvising.Application.Students;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Application.Registration;

public enum RegistrationState
{
    /// <summary>No period is open for the student.</summary>
    Closed,

    /// <summary>The student can register, and has chosen nothing.</summary>
    NotStarted,

    /// <summary>A draft waits for the confirmation.</summary>
    Draft,

    /// <summary>The student has courses and no draft.</summary>
    Registered,
}

/// <param name="State">What the student can do now.</param>
/// <param name="Semester">The one open for registration, or else the running one.</param>
/// <param name="PeriodType">Null when the registration is closed.</param>
/// <param name="ClosesAt">Null when the registration is closed.</param>
/// <param name="MinCredits">The student's own limit. Null when the registration is closed.</param>
/// <param name="MaxCredits">The student's own limit. Null when the registration is closed.</param>
/// <param name="TotalCredits">Of the courses below.</param>
/// <param name="Courses">The student's semester as it is, or as it will be when the draft is confirmed.</param>
public sealed record RegistrationOverview(
    RegistrationState State, SemesterItem Semester, PeriodType? PeriodType, DateTime? ClosesAt, int? MinCredits,
    int? MaxCredits, int TotalCredits, IReadOnlyList<OverviewCourse> Courses);

/// <param name="IsRegistered">False for a course that is only in the draft.</param>
public sealed record OverviewCourse(
    int CourseId, string CourseCode, string TitleAr, byte CreditHours, bool IsRegistered);

/// <summary>Where a student stands with the registration, for a first page. It changes nothing.</summary>
internal sealed class RegistrationOverviewReader(
    RegistrationContext registration, IRegistrationReader reader, IRegistrationStore store)
{
    /// <returns>Null when no semester is open or running.</returns>
    public async Task<RegistrationOverview?> ReadAsync(Student student, CancellationToken cancellationToken)
    {
        // A student whose file is not active cannot register, whatever is open for the others.
        var period = student.Status == StudentStatus.Active
            ? await registration.FindOpenPeriodAsync(student.StudentId, null, cancellationToken)
            : null;
        if ((period?.Semester ?? await reader.GetRunningSemesterAsync(cancellationToken)) is not { } semester)
        {
            return null;
        }

        var registered = (await reader.GetRegisteredCoursesAsync(
                student.StudentId, semester.SemesterId, cancellationToken))
            .Select(c => new OverviewCourse(c.CourseId, c.CourseCode, c.TitleAr, c.CreditHours, IsRegistered: true))
            .ToList();
        if (period is null)
        {
            return View(RegistrationState.Closed, registered, null);
        }

        var draft = await store.GetDraftIdAsync(student.StudentId, semester.SemesterId, cancellationToken) is { } id
            ? await store.GetAsync(id, cancellationToken)
            : null;
        var chosen = draft?.Items.Select(i => i.CourseId).ToList() ?? [];
        var facts = await registration.ReadAsync(student, semester, period, chosen, cancellationToken);
        if (draft is null)
        {
            return View(registered.Count > 0 ? RegistrationState.Registered : RegistrationState.NotStarted,
                registered, CreditLimits.Of(facts));
        }

        // A draft from an earlier period keeps its meaning: only an add/drop draft lists the whole semester.
        var asDrafted = facts with { Period = facts.Period! with { Type = draft.Period.PeriodType } };
        var held = registered.ToDictionary(c => c.CourseId);
        return View(RegistrationState.Draft,
        [
            .. RegistrationRules.Check(asDrafted, chosen).SemesterCourseIds
                .Select(c => held.GetValueOrDefault(c) ?? Chosen(facts.Courses[c]))
                .OrderBy(c => c.CourseCode, StringComparer.Ordinal),
        ], CreditLimits.Of(facts));

        RegistrationOverview View(
            RegistrationState state, IReadOnlyList<OverviewCourse> courses, (int Min, int Max)? limits) => new(
            state, SemesterItem.From(semester), period?.PeriodType, period?.ScheduledCloseAt, limits?.Min, limits?.Max,
            courses.Sum(c => c.CreditHours), courses);
    }

    private static OverviewCourse Chosen(CourseFacts course) =>
        new(course.CourseId, course.Code, course.Title, course.CreditHours, IsRegistered: false);
}
