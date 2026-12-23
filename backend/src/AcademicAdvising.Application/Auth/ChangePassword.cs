using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Identity;
using FluentValidation;

namespace AcademicAdvising.Application.Auth;

/// <summary>Staff only: the student code never changes.</summary>
public sealed record ChangePassword(string CurrentPassword, string NewPassword);

internal sealed class ChangePasswordValidator : AbstractValidator<ChangePassword>
{
    public ChangePasswordValidator(AuthPolicy policy)
    {
        RuleFor(r => r.CurrentPassword).NotEmpty().MaximumLength(PasswordRules.MaxLength)
            .WithName("كلمة المرور الحالية");
        RuleFor(r => r.NewPassword).NotEmpty().MinimumLength(policy.MinPasswordLength)
            .MaximumLength(PasswordRules.MaxLength).WithName("كلمة المرور الجديدة");
        RuleFor(r => r.NewPassword).NotEqual(r => r.CurrentPassword)
            .WithMessage("كلمة المرور الجديدة يجب أن تختلف عن الحالية");
    }
}

internal sealed class ChangePasswordHandler(
    IRequestContext context, IUserRepository users, IRefreshTokenRepository refreshTokens, IPasswordHasher hasher,
    CredentialCheck check, SessionStarter sessions, IAuditTrail audit, IUnitOfWork unitOfWork, AuthPolicy policy,
    TimeProvider clock) : ICommandHandler<ChangePassword, AuthSession>
{
    public async Task<Result<AuthSession>> HandleAsync(ChangePassword request, CancellationToken cancellationToken)
    {
        Result<AuthSession> result = Error.Unauthorized();
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var user = await users.GetForUpdateAsync(context.RequiredUserId(), token);
            var now = clock.GetUtcNow().UtcDateTime;
            result = await ChangeAsync(user, request, now, token);
            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return result;
    }

    private async Task<Result<AuthSession>> ChangeAsync(
        User user, ChangePassword request, DateTime now, CancellationToken cancellationToken)
    {
        if (!user.IsActive)
        {
            return Error.Unauthorized();
        }

        // Counted like a failed login, or an open browser would allow guessing without a limit.
        if (user.IsLockedAt(now) || !hasher.Verify(user.PasswordHash, request.CurrentPassword))
        {
            if (!user.IsLockedAt(now))
            {
                check.CountFailure(user, now);
            }

            return Error.Validation([new("currentPassword", "كلمة المرور الحالية غير صحيحة")]);
        }

        user.ChangePassword(hasher.Hash(request.NewPassword));
        audit.Record("PASSWORD_CHANGED", AuditCategory.Admin, user.UserId);

        // Whoever knew the old password is signed out everywhere. This device continues with a new session.
        foreach (var refreshToken in await refreshTokens.GetUnrevokedAsync(user.UserId, cancellationToken))
        {
            refreshToken.Revoke(now);
        }

        return sessions.Start(user, now, now + policy.SessionLifetime);
    }
}
