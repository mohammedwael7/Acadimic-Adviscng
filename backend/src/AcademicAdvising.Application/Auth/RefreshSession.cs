using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Identity;
using FluentValidation;

namespace AcademicAdvising.Application.Auth;

/// <summary>Exchanges a refresh token for a new pair. Each refresh token works once.</summary>
public sealed record RefreshSession(string RefreshToken);

internal sealed class RefreshSessionValidator : AbstractValidator<RefreshSession>
{
    public RefreshSessionValidator() => RuleFor(r => r.RefreshToken).NotEmpty().MaximumLength(200);
}

internal sealed class RefreshSessionHandler(
    IRefreshTokenRepository refreshTokens, IUserRepository users, ITokenIssuer tokens, SessionStarter sessions,
    IAuditTrail audit, IUnitOfWork unitOfWork, TimeProvider clock) : ICommandHandler<RefreshSession, AuthSession>
{
    private static readonly Error Ended = Error.Unauthorized("انتهت الجلسة. سجل الدخول مرة أخرى", "SESSION_ENDED");

    public async Task<Result<AuthSession>> HandleAsync(RefreshSession request, CancellationToken cancellationToken)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        if (await refreshTokens.GetByHashAsync(hash, cancellationToken) is not { } sent)
        {
            return Ended;
        }

        Result<AuthSession> result = Ended;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // Locking the user first makes two uses of one token run one after the other.
            var user = await users.GetForUpdateAsync(sent.UserId, token);
            var unrevoked = await refreshTokens.GetUnrevokedAsync(sent.UserId, token);
            var now = clock.GetUtcNow().UtcDateTime;
            if (!unrevoked.Contains(sent))
            {
                EndSession(sent, unrevoked, now);
            }
            else if (sent.IsActiveAt(now) && user.IsActive)
            {
                sent.Revoke(now);

                // The end of the session does not move, so a stolen token cannot be renewed for ever.
                result = sessions.Start(user, now, sent.ExpiresAt);
            }

            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return result;
    }

    /// <summary>
    /// A token came a second time, so either the user or a thief holds an old copy. Nobody can tell which, so the
    /// session ends for both. All tokens of one session share their end, and other sessions are not touched.
    /// </summary>
    private void EndSession(RefreshToken sent, IReadOnlyList<RefreshToken> unrevoked, DateTime now)
    {
        var successors = unrevoked.Where(t => t.ExpiresAt == sent.ExpiresAt).ToList();
        if (successors.Count > 0)
        {
            successors.ForEach(t => t.Revoke(now));
            audit.Record("REFRESH_TOKEN_REUSED", AuditCategory.Admin, sent.UserId);
        }
    }
}
