using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Application.Recommendations;

/// <summary>The courses that the system suggests to a student for a semester. Advisors do not write any (DEC-19).</summary>
/// <param name="Student">A student id, or "me".</param>
/// <param name="SemesterId">Null means the semester whose registration is open, or else the next one.</param>
public sealed record GetSystemPlan(string Student, int? SemesterId);

/// <param name="Priority">1 is the most important.</param>
/// <param name="IsRegistered">The student already holds it in the semester.</param>
public sealed record SuggestedCourseView(
    int RecItemId, int CourseId, string CourseCode, string TitleAr, byte CreditHours, RecommendationKind Kind,
    byte Priority, string ReasonCode, string? ReasonText, bool IsRegistered);

/// <param name="SetId">What the button of the plan sends. Null when there is nothing to suggest.</param>
/// <param name="TotalCredits">Of the suggested courses.</param>
/// <param name="MinCredits">The student's own limit. The plan can be below it when few courses are open.</param>
/// <param name="MaxCredits">The student's own limit.</param>
public sealed record SystemPlanView(
    int? SetId, int SemesterId, DateTime? GeneratedAt, int TotalCredits, int MinCredits, int MaxCredits,
    IReadOnlyList<SuggestedCourseView> Courses);

internal sealed class GetSystemPlanHandler(
    IStudentScope scope, IStudentRepository students, IRegistrationReader reader, RegistrationContext registration,
    IRecommendationRepository recommendations, SystemPlan systemPlan) : IQueryHandler<GetSystemPlan, SystemPlanView>
{
    public async Task<Result<SystemPlanView>> HandleAsync(GetSystemPlan request, CancellationToken cancellationToken)
    {
        var resolved = await scope.ResolveAsync(request.Student, cancellationToken);
        if (!resolved.IsSuccess)
        {
            return resolved.Error!;
        }

        var student = (await students.GetByIdAsync(resolved.Value, cancellationToken))!;
        var period = await registration.FindOpenPeriodAsync(student.StudentId, request.SemesterId, cancellationToken);
        var semester = period?.Semester ?? (request.SemesterId is { } id
            ? await reader.GetSemesterAsync(id, cancellationToken)
            : await recommendations.GetNextSemesterAsync(cancellationToken));
        if (semester is null)
        {
            return request.SemesterId is null
                ? Error.NotFound("لا يوجد فصل دراسي قادم الآن", "NO_NEXT_SEMESTER")
                : Error.NotFound("الفصل الدراسي غير موجود");
        }

        var (set, facts) = await systemPlan.RefreshAsync(student, semester, period, cancellationToken);
        var (min, max) = CreditLimits.Of(facts);
        var courses = (set?.Items ?? []).OrderBy(i => i.Priority).Select(i => View(i, facts)).ToList();
        return new SystemPlanView(
            set?.SetId, semester.SemesterId, set?.GeneratedAt, courses.Sum(c => c.CreditHours), min, max, courses);
    }

    private static SuggestedCourseView View(CourseRecommendationItem item, RegistrationFacts facts)
    {
        var course = facts.Courses[item.CourseId];
        return new(
            item.RecItemId, course.CourseId, course.Code, course.Title, course.CreditHours, item.Kind, item.Priority,
            item.ReasonCode, item.ReasonText, facts.RegisteredCredits.ContainsKey(course.CourseId));
    }
}
