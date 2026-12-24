using System.Net.Mail;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using FluentValidation;

namespace AcademicAdvising.Application.Advisors;

/// <summary>Replaces the advisor's own contact data. A field that is empty or missing is removed.</summary>
/// <param name="PhoneNumber">Digits, with or without a plus sign in front.</param>
/// <param name="AlternateEmail">For contact only. The university email stays the one to sign in with.</param>
public sealed record SaveAdvisorContact(string? PhoneNumber, string? AlternateEmail);

internal sealed class SaveAdvisorContactValidator : AbstractValidator<SaveAdvisorContact>
{
    public SaveAdvisorContactValidator()
    {
        RuleFor(c => c.PhoneNumber).MaximumLength(20).Matches(@"^\s*(\+?[0-9]+)?\s*$").WithName("رقم التواصل");
        RuleFor(c => c.AlternateEmail).MaximumLength(256).Must(BeAnAddress).WithName("البريد البديل")
            .WithMessage("أدخل بريدًا إلكترونيًا صحيحًا");
    }

    private static bool BeAnAddress(string? email) => string.IsNullOrWhiteSpace(email)
        || (MailAddress.TryCreate(email.Trim(), out var parsed) && parsed.Address == email.Trim());
}

internal sealed class SaveAdvisorContactHandler(
    IRequestContext context, IAdvisorRepository advisors, IUserRepository users, IUnitOfWork unitOfWork)
    : ICommandHandler<SaveAdvisorContact, AdvisorProfile>
{
    public async Task<Result<AdvisorProfile>> HandleAsync(
        SaveAdvisorContact request, CancellationToken cancellationToken)
    {
        var userId = context.RequiredUserId();
        if (await advisors.GetAsync(userId, cancellationToken) is null
            || await users.GetByIdAsync(userId, cancellationToken) is not { } user)
        {
            return AdvisorProfile.NotFound;
        }

        // The photo is part of the same method, so the current one goes back in.
        user.UpdateContact(request.PhoneNumber, request.AlternateEmail, user.PhotoRef);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AdvisorProfile.Of((await advisors.GetAsync(userId, cancellationToken))!);
    }
}
