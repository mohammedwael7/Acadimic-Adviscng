using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Application.Advisors;

/// <summary>
/// The signed-in advisor's own data. The advisor changes the contact data with <see cref="SaveAdvisorContact"/>, and
/// everything else belongs to the Admin.
/// </summary>
public sealed record GetAdvisorProfile;

public sealed record AdvisorProfile(
    int AdvisorId, string FullNameAr, string? FullNameEn, string? AcademicTitle, ReferenceItem Department,
    string Email, string? AlternateEmail, string? PhoneNumber, string? OfficeHours, string? OfficeLocation)
{
    internal static Error NotFound => Error.NotFound("لا يوجد ملف مرشد لهذا الحساب", "ADVISOR_PROFILE_NOT_FOUND");

    internal static AdvisorProfile Of(Advisor advisor) => new(
        advisor.AdvisorId, advisor.User.FullNameAr, advisor.User.FullNameEn, advisor.AcademicTitle,
        ReferenceItem.From(advisor.Department), advisor.User.Email, advisor.User.AlternateEmail,
        advisor.User.PhoneNumber, advisor.OfficeHours, advisor.OfficeLocation);
}

internal sealed class GetAdvisorProfileHandler(IRequestContext context, IAdvisorRepository advisors)
    : IQueryHandler<GetAdvisorProfile, AdvisorProfile>
{
    public async Task<Result<AdvisorProfile>> HandleAsync(
        GetAdvisorProfile request, CancellationToken cancellationToken) =>
        await advisors.GetAsync(context.RequiredUserId(), cancellationToken) is { } advisor
            ? AdvisorProfile.Of(advisor)
            : AdvisorProfile.NotFound;
}
