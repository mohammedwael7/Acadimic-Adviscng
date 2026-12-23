using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.People;
using FluentValidation;

namespace AcademicAdvising.Application.Auth;

/// <summary>
/// The "get my code" screen (DEC-09). It shows the student's password to anyone who knows the national id. The
/// owner accepted that risk, so every use is rate limited and audited.
/// </summary>
public sealed record GetStudentCode(string NationalId);

/// <param name="Name">The Arabic name.</param>
/// <param name="NationalId">As it was asked for.</param>
/// <param name="StudentCode">The code to sign in with.</param>
/// <param name="Faculty">Always the Faculty of Science.</param>
/// <param name="Level">1 to 4.</param>
/// <param name="Department">The program after streaming, and the division before it.</param>
/// <param name="Gender">Null when the college data has none.</param>
/// <param name="Nationality">Null when the college data has none.</param>
public sealed record StudentCodeCard(
    string Name, string NationalId, string StudentCode, string Faculty, byte Level, string Department,
    Gender? Gender, string? Nationality);

internal sealed class GetStudentCodeValidator : AbstractValidator<GetStudentCode>
{
    public GetStudentCodeValidator() => RuleFor(r => r.NationalId).IsNationalId();
}

// A command, because it writes an audit entry.
internal sealed class GetStudentCodeHandler(IStudentRepository students, IAuditTrail audit, IUnitOfWork unitOfWork)
    : ICommandHandler<GetStudentCode, StudentCodeCard>
{
    private const string Faculty = "كلية العلوم";

    public async Task<Result<StudentCodeCard>> HandleAsync(
        GetStudentCode request, CancellationToken cancellationToken)
    {
        if (await students.GetByNationalIdAsync(request.NationalId, cancellationToken) is not
            { User.IsActive: true } student)
        {
            return Error.NotFound("لم يتم العثور على بيانات");
        }

        audit.Record("STUDENT_CODE_VIEWED", AuditCategory.Admin, student.UserId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new StudentCodeCard(
            student.User.FullNameAr, student.NationalId, student.StudentNumber, Faculty, student.AcademicLevel,
            student.Program?.NameAr ?? student.Division.NameAr, student.Gender, student.Nationality);
    }
}
