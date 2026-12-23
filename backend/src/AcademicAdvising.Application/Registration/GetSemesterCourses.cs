using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;

namespace AcademicAdvising.Application.Registration;

/// <summary>The courses the student is registered in.</summary>
/// <param name="Student">A student id, or "me".</param>
/// <param name="SemesterId">Null means the semester open for registration, or else the running one.</param>
public sealed record GetSemesterCourses(string Student, int? SemesterId);

public sealed record SemesterCoursesView(int SemesterId, int TotalCredits, IReadOnlyList<RegisteredCourse> Courses);

/// <summary>It says nothing about results, because those may not be published yet.</summary>
internal sealed class GetSemesterCoursesHandler(
    IStudentScope scope, IRegistrationReader reader, RegistrationContext registration)
    : IQueryHandler<GetSemesterCourses, SemesterCoursesView>
{
    public async Task<Result<SemesterCoursesView>> HandleAsync(
        GetSemesterCourses request, CancellationToken cancellationToken)
    {
        var student = await scope.ResolveAsync(request.Student, cancellationToken);
        if (!student.IsSuccess)
        {
            return student.Error!;
        }

        var semester = request.SemesterId is { } id
            ? await reader.GetSemesterAsync(id, cancellationToken)
            : (await registration.FindOpenPeriodAsync(student.Value, null, cancellationToken))?.Semester
                ?? await reader.GetRunningSemesterAsync(cancellationToken);
        if (semester is null)
        {
            return Error.NotFound("الفصل الدراسي غير موجود");
        }

        var courses = await reader.GetRegisteredCoursesAsync(student.Value, semester.SemesterId, cancellationToken);
        return new SemesterCoursesView(semester.SemesterId, courses.Sum(c => c.CreditHours), courses);
    }
}
