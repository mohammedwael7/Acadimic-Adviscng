using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Domain.Identity;

namespace AcademicAdvising.Application.Common.Security;

/// <summary>
/// Decides whether the signed-in user may touch a student's data (BR-SEC-01). Every use case about one student
/// asks here first, because a role alone does not stop a student from asking for another student's id.
/// </summary>
public interface IStudentScope
{
    /// <param name="student">A student id, or "me" for the signed-in student.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>
    /// The student id. Outside the scope the answer is "not found", so nobody can find out which ids exist.
    /// </returns>
    Task<Result<int>> ResolveAsync(string student, CancellationToken cancellationToken = default);
}

internal sealed class StudentScope(IRequestContext context, IStudentRepository students) : IStudentScope
{
    private const string Me = "me";

    public async Task<Result<int>> ResolveAsync(string student, CancellationToken cancellationToken = default)
    {
        var userId = context.RequiredUserId();
        if (context.Roles.Contains(RoleName.Student))
        {
            var own = await students.GetIdByUserIdAsync(userId, cancellationToken);
            return own is not null && (student == Me || student == own.ToString()) ? own.Value : Error.NotFound();
        }

        // Coordinators and admins get their own scope in Phase 2. Until then they see no student file.
        return context.Roles.Contains(RoleName.AcademicAdvisor)
            && int.TryParse(student, out var id)
            && await students.IsCurrentAdvisorAsync(userId, id, cancellationToken)
                ? id
                : Error.NotFound();
    }
}
