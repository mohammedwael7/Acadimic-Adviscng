using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Application.Registration;

/// <summary>The courses of the student's plan, and for each one whether it can be taken in the semester.</summary>
/// <param name="Student">A student id, or "me".</param>
/// <param name="SemesterId">Null means the semester whose registration is open.</param>
public sealed record GetEligibleCourses(string Student, int? SemesterId);

/// <param name="SeatsLeft">Null when the course is not offered or has no limit.</param>
/// <param name="Reasons">Why it is not eligible. An eligible course can still have a Warning.</param>
public sealed record EligibleCourseView(
    int CourseId, string CourseCode, string TitleAr, byte CreditHours, byte? Level, string Category,
    int? ElectiveGroupId, bool IsOffered, int? SeatsLeft, bool IsRegistered, bool IsEligible,
    IReadOnlyList<RuleResultView> Reasons);

/// <param name="RegisteredCredits">What the student already holds in the semester.</param>
/// <param name="MinCredits">The student's own limit.</param>
/// <param name="MaxCredits">The student's own limit.</param>
/// <param name="Blockers">What stops any registration now, such as a closed period.</param>
public sealed record EligibleCoursesView(
    int SemesterId, int RegisteredCredits, int MinCredits, int MaxCredits, IReadOnlyList<RuleResultView> Blockers,
    IReadOnlyList<EligibleCourseView> Courses);

internal sealed class GetEligibleCoursesHandler(
    IStudentScope scope, IStudentRepository students, IRegistrationReader reader, RegistrationContext registration)
    : IQueryHandler<GetEligibleCourses, EligibleCoursesView>
{
    public async Task<Result<EligibleCoursesView>> HandleAsync(
        GetEligibleCourses request, CancellationToken cancellationToken)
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
            : null);
        if (semester is null)
        {
            return request.SemesterId is null
                ? Error.NotFound("لا توجد فترة تسجيل مفتوحة الآن", "NO_OPEN_PERIOD")
                : Error.NotFound("الفصل الدراسي غير موجود");
        }

        var facts = await registration.ReadAsync(student, semester, period, [], cancellationToken);
        var (min, max) = CreditLimits.Of(facts);
        return new EligibleCoursesView(
            semester.SemesterId, facts.RegisteredCredits.Values.Sum(c => c), min, max,
            [.. RegistrationRules.CheckStudent(facts).Select(f => RuleResultView.From(f, facts))],
            [
                .. facts.Curriculum.Courses.DistinctBy(c => c.CourseId).OrderBy(c => c.Level ?? byte.MaxValue)
                    .ThenBy(c => facts.Courses[c.CourseId].Code, StringComparer.Ordinal)
                    .Select(planned => View(planned, facts)),
            ]);
    }

    private static EligibleCourseView View(Domain.Curriculum.CurriculumCourse planned, RegistrationFacts facts)
    {
        var course = facts.Courses[planned.CourseId];
        var reasons = RegistrationRules.CheckCourse(facts, planned.CourseId);
        return new(
            course.CourseId, course.Code, course.Title, course.CreditHours, planned.Level, planned.Category,
            planned.ElectiveGroupId, course.Offer is not null, course.Offer?.SeatsLeft,
            facts.RegisteredCredits.ContainsKey(course.CourseId), reasons.All(r => r.Severity != ValidationSeverity.Fail),
            [.. reasons.Select(r => RuleResultView.From(r, facts))]);
    }
}
