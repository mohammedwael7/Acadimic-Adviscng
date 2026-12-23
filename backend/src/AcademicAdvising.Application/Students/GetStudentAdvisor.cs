using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Application.Students;

/// <param name="Student">A student id, or "me".</param>
public sealed record GetStudentAdvisor(string Student);

public sealed record AdvisorCard(
    int AdvisorId, string FullNameAr, string? FullNameEn, string? AcademicTitle, string Email, string? OfficeHours,
    string? OfficeLocation, ReferenceItem Department)
{
    public static AdvisorCard From(Advisor advisor) => new(
        advisor.AdvisorId, advisor.User.FullNameAr, advisor.User.FullNameEn, advisor.AcademicTitle, advisor.User.Email,
        advisor.OfficeHours, advisor.OfficeLocation, ReferenceItem.From(advisor.Department));
}

internal sealed class GetStudentAdvisorHandler(IStudentScope scope, IStudentFileRepository files)
    : IQueryHandler<GetStudentAdvisor, AdvisorCard>
{
    public async Task<Result<AdvisorCard>> HandleAsync(GetStudentAdvisor request, CancellationToken cancellationToken)
    {
        var allowed = await scope.ResolveAsync(request.Student, cancellationToken);
        if (!allowed.IsSuccess)
        {
            return allowed.Error!;
        }

        return await files.GetAdvisorAsync(allowed.Value, cancellationToken) is { } advisor
            ? AdvisorCard.From(advisor)
            : Error.NotFound("لم يتم تحديد مرشد أكاديمي بعد", "ADVISOR_NOT_ASSIGNED");
    }
}
