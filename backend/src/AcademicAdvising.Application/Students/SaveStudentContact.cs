using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.Common.Validation;
using FluentValidation;

namespace AcademicAdvising.Application.Students;

/// <summary>
/// Replaces the signed-in student's own contact data. A field that is empty or missing is removed. Everything else
/// in the file belongs to the Admin.
/// </summary>
/// <param name="PhoneNumber">Digits, with or without a plus sign in front.</param>
/// <param name="AlternateEmail">For contact only. Nothing is sent to it, and it opens no account.</param>
public sealed record SaveStudentContact(string? PhoneNumber, string? AlternateEmail);

public sealed record StudentContact(string? PhoneNumber, string? AlternateEmail);

internal sealed class SaveStudentContactValidator : AbstractValidator<SaveStudentContact>
{
    public SaveStudentContactValidator()
    {
        RuleFor(c => c.PhoneNumber).PhoneNumber();
        RuleFor(c => c.AlternateEmail).AlternateEmail();
    }
}

internal sealed class SaveStudentContactHandler(
    IRequestContext context, IUserRepository users, IUnitOfWork unitOfWork)
    : ICommandHandler<SaveStudentContact, StudentContact>
{
    public async Task<Result<StudentContact>> HandleAsync(
        SaveStudentContact request, CancellationToken cancellationToken)
    {
        if (await users.GetByIdAsync(context.RequiredUserId(), cancellationToken) is not { } user)
        {
            return Error.NotFound();
        }

        // The photo is part of the same method, so the current one goes back in.
        user.UpdateContact(request.PhoneNumber, request.AlternateEmail, user.PhotoRef);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new StudentContact(user.PhoneNumber, user.AlternateEmail);
    }
}
