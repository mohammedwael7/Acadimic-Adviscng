using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Application.Students;

/// <param name="Student">A student id, or "me".</param>
public sealed record GetProfile(string Student);

/// <param name="StudentId">The student.</param>
/// <param name="StudentNumber">The student code.</param>
/// <param name="NationalId">
/// Only for the student. Together with the code it opens the account, so the advisor gets null.
/// </param>
/// <param name="FullNameAr">The Arabic name.</param>
/// <param name="FullNameEn">The English name.</param>
/// <param name="Email">The university email.</param>
/// <param name="AlternateEmail">Another email of the student.</param>
/// <param name="PhoneNumber">The phone number.</param>
/// <param name="Gender">Male or Female.</param>
/// <param name="Nationality">The nationality.</param>
/// <param name="Division">The admission division. It stays after streaming.</param>
/// <param name="Program">Null until streaming (Art. 11).</param>
/// <param name="Department">The department of the program.</param>
/// <param name="AcademicLevel">The official level, 1 to 4.</param>
/// <param name="Status">Active, Suspended, Dismissed, Graduated or Cancelled.</param>
/// <param name="AdmissionSemester">The first semester.</param>
/// <param name="GraduationDate">Null until graduation.</param>
/// <param name="Advisor">The current advisor, if there is one.</param>
/// <param name="CumulativeGpa">The last published one.</param>
/// <param name="Standing">The standing that belongs to it.</param>
/// <param name="FiguresOf">The semester of the average and the standing.</param>
/// <param name="EarnedCredits">The hours of all published passes, also outside the plan.</param>
/// <param name="Progress">The way to graduation (FR-PROF-04).</param>
public sealed record StudentProfile(
    int StudentId, string StudentNumber, string? NationalId, string FullNameAr, string? FullNameEn, string Email,
    string? AlternateEmail, string? PhoneNumber, Gender? Gender, string? Nationality, ReferenceItem Division,
    ReferenceItem? Program, ReferenceItem? Department, byte AcademicLevel, StudentStatus Status,
    SemesterItem AdmissionSemester, DateOnly? GraduationDate, AdvisorCard? Advisor, decimal? CumulativeGpa,
    StandingItem? Standing, SemesterItem? FiguresOf, int EarnedCredits, StudentProgress Progress);

internal sealed class GetProfileHandler(
    IStudentScope scope, IRequestContext context, IStudentFileRepository files, StudentRecordReader records,
    ProgressCalculator calculator) : IQueryHandler<GetProfile, StudentProfile>
{
    public async Task<Result<StudentProfile>> HandleAsync(GetProfile request, CancellationToken cancellationToken)
    {
        var allowed = await scope.ResolveAsync(request.Student, cancellationToken);
        if (!allowed.IsSuccess)
        {
            return allowed.Error!;
        }

        var student = await files.GetStudentAsync(allowed.Value, cancellationToken);
        var advisor = await files.GetAdvisorAsync(student.StudentId, cancellationToken);
        var record = await records.ReadAsync(student, cancellationToken);
        var progress = await calculator.CalculateAsync(student, record, cancellationToken);
        var user = student.User;
        return new StudentProfile(
            student.StudentId, student.StudentNumber,
            context.Roles.Contains(RoleName.Student) ? student.NationalId : null,
            user.FullNameAr, user.FullNameEn, user.Email, user.AlternateEmail, user.PhoneNumber, student.Gender,
            student.Nationality, ReferenceItem.From(student.Division),
            student.Program is null ? null : ReferenceItem.From(student.Program),
            student.Program is null ? null : ReferenceItem.From(student.Program.Department),
            student.AcademicLevel, student.Status, SemesterItem.From(student.AdmissionSemester),
            student.GraduationDate, advisor is null ? null : AdvisorCard.From(advisor),
            record.Latest?.CumulativeGpa, record.Latest?.Standing, record.Latest?.Semester, record.EarnedCredits,
            progress);
    }
}
