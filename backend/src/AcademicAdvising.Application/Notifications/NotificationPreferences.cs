using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;
using FluentValidation;

namespace AcademicAdvising.Application.Notifications;

/// <param name="EmailEnabled">The user's choice.</param>
/// <param name="EmailVerified">False means that no email is sent, whatever the choice is.</param>
public sealed record NotificationPreferences(bool EmailEnabled, bool EmailVerified)
{
    internal static NotificationPreferences Of(User user) => new(user.NotifyByEmail, user.EmailVerifiedAt is not null);
}

public sealed record GetNotificationPreferences;

internal sealed class GetNotificationPreferencesHandler(IRequestContext context, IUserRepository users)
    : IQueryHandler<GetNotificationPreferences, NotificationPreferences>
{
    public async Task<Result<NotificationPreferences>> HandleAsync(
        GetNotificationPreferences request, CancellationToken cancellationToken) =>
        await users.GetByIdAsync(context.RequiredUserId(), cancellationToken) is { } user
            ? NotificationPreferences.Of(user)
            : Error.Unauthorized();
}

/// <param name="EmailEnabled">Nullable, so that a request without it is refused instead of turning email off.</param>
public sealed record SetNotificationPreferences(bool? EmailEnabled);

internal sealed class SetNotificationPreferencesValidator : AbstractValidator<SetNotificationPreferences>
{
    public SetNotificationPreferencesValidator() =>
        RuleFor(c => c.EmailEnabled).NotNull().WithName("تفعيل البريد");
}

internal sealed class SetNotificationPreferencesHandler(
    IRequestContext context, IUserRepository users, IUnitOfWork unitOfWork)
    : ICommandHandler<SetNotificationPreferences, NotificationPreferences>
{
    public async Task<Result<NotificationPreferences>> HandleAsync(
        SetNotificationPreferences request, CancellationToken cancellationToken)
    {
        if (await users.GetByIdAsync(context.RequiredUserId(), cancellationToken) is not { } user)
        {
            return Error.Unauthorized();
        }

        user.SetEmailNotifications(request.EmailEnabled!.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return NotificationPreferences.Of(user);
    }
}
