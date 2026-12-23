using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using FluentValidation;

namespace AcademicAdvising.Application.Auth;

/// <summary>Ends the session of one refresh token. The user's other devices stay signed in.</summary>
public sealed record Logout(string RefreshToken);

internal sealed class LogoutValidator : AbstractValidator<Logout>
{
    public LogoutValidator() => RuleFor(r => r.RefreshToken).NotEmpty().MaximumLength(200);
}

internal sealed class LogoutHandler(
    IRequestContext context, IRefreshTokenRepository refreshTokens, IUserRepository users, ITokenIssuer tokens,
    IUnitOfWork unitOfWork, TimeProvider clock) : ICommandHandler<Logout, Done>
{
    public async Task<Result<Done>> HandleAsync(Logout request, CancellationToken cancellationToken)
    {
        var userId = context.RequiredUserId();
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // The same lock as a renewal, so that a renewal at this moment cannot leave a session behind.
            await users.GetForUpdateAsync(userId, token);
            var own = (await refreshTokens.GetUnrevokedAsync(userId, token)).SingleOrDefault(t => t.TokenHash == hash);
            own?.Revoke(clock.GetUtcNow().UtcDateTime);
            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);

        // Already signed out is also signed out.
        return new Done();
    }
}
