using System.Security.Cryptography;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Identity;
using FluentValidation;

namespace AcademicAdvising.Application.Auth;

/// <summary>Sends a code to the university email. The answer is the same whether or not the account exists.</summary>
public sealed record RequestPasswordResetCode(string Email);

/// <summary>Checks the code before the screen asks for a new password. The code keeps working.</summary>
public sealed record VerifyPasswordResetCode(string Email, string Code);

/// <summary>Sets the new password, opens a locked account and signs out every device.</summary>
public sealed record ResetPassword(string Email, string Code, string NewPassword);

/// <summary>No document gives these numbers (OQ-13), so they are settings and not constants.</summary>
/// <param name="CodeLifetime">How long a code works.</param>
/// <param name="MaxAttempts">Wrong guesses before the code stops working.</param>
/// <param name="ResendAfter">The wait before another code is sent.</param>
public sealed record PasswordResetPolicy(TimeSpan CodeLifetime, int MaxAttempts, TimeSpan ResendAfter);

public interface IPasswordResetCodeRepository
{
    Task<PasswordResetCode?> GetAsync(int userId, CancellationToken cancellationToken = default);

    void Add(PasswordResetCode code);

    void Remove(PasswordResetCode code);
}

internal static class ResetCode
{
    /// <summary>The screen has five boxes.</summary>
    private const int Length = 5;

    public static string New() => RandomNumberGenerator.GetInt32(100_000).ToString($"D{Length}");

    public static void IsResetCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().Must(value => value is null || (value.Length == Length && value.All(char.IsAsciiDigit)))
            .WithMessage($"الكود يجب أن يتكون من {Length} أرقام").WithName("الكود");

    public static void IsStaffEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(256).WithName("البريد الجامعي");
}

internal sealed class RequestPasswordResetCodeValidator : AbstractValidator<RequestPasswordResetCode>
{
    public RequestPasswordResetCodeValidator() => RuleFor(r => r.Email).IsStaffEmail();
}

internal sealed class VerifyPasswordResetCodeValidator : AbstractValidator<VerifyPasswordResetCode>
{
    public VerifyPasswordResetCodeValidator()
    {
        RuleFor(r => r.Email).IsStaffEmail();
        RuleFor(r => r.Code).IsResetCode();
    }
}

internal sealed class ResetPasswordValidator : AbstractValidator<ResetPassword>
{
    public ResetPasswordValidator(AuthPolicy policy)
    {
        RuleFor(r => r.Email).IsStaffEmail();
        RuleFor(r => r.Code).IsResetCode();
        RuleFor(r => r.NewPassword).NotEmpty().MinimumLength(policy.MinPasswordLength)
            .MaximumLength(PasswordRules.MaxLength).WithName("كلمة المرور الجديدة");
    }
}

internal sealed class RequestPasswordResetCodeHandler(
    IUserRepository users, IPasswordResetCodeRepository codes, IPasswordHasher hasher, IEmailQueue emails,
    IAuditTrail audit, IUnitOfWork unitOfWork, EmailPolicy emailPolicy, PasswordResetPolicy policy,
    TimeProvider clock) : ICommandHandler<RequestPasswordResetCode, Done>
{
    public async Task<Result<Done>> HandleAsync(
        RequestPasswordResetCode request, CancellationToken cancellationToken)
    {
        if (!emailPolicy.IsEnabled)
        {
            return Error.Unavailable("إرسال البريد غير متاح حاليًا. تواصل مع مسؤول النظام", "EMAIL_UNAVAILABLE");
        }

        // Before anything is looked up. Hashing is slow, so an unknown account must not skip it and answer faster.
        var code = ResetCode.New();
        var codeHash = hasher.Hash(code);
        var found = await users.GetByEmailAsync(request.Email, cancellationToken);
        if (found is null)
        {
            return new Done();
        }

        string? sendTo = null;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var user = await users.GetForUpdateAsync(found.UserId, token);
            if (PasswordResetAccess.IsAllowed(user) && await IssueAsync(user.UserId, codeHash, token))
            {
                audit.Record("PASSWORD_RESET_REQUESTED", AuditCategory.Admin, user.UserId);
                await unitOfWork.SaveChangesAsync(token);
                sendTo = user.Email;
            }
        }, cancellationToken);

        if (sendTo is not null)
        {
            emails.Enqueue(new EmailMessage(sendTo, "كود إعادة تعيين كلمة المرور",
                $"كود إعادة تعيين كلمة المرور هو: {code}\n"
                + $"الكود صالح لمدة {policy.CodeLifetime.TotalMinutes:0} دقيقة.\n"
                + "إذا لم تطلب هذا الكود، تجاهل هذه الرسالة ولا تشارك الكود مع أحد."));
        }

        return new Done();
    }

    private async Task<bool> IssueAsync(int userId, string codeHash, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (await codes.GetAsync(userId, cancellationToken) is not { } current)
        {
            codes.Add(new PasswordResetCode(userId, codeHash, now, policy.CodeLifetime));
            return true;
        }

        if (!current.CanBeReplacedAt(now, policy.MaxAttempts, policy.ResendAfter))
        {
            return false;
        }

        current.Replace(codeHash, now, policy.CodeLifetime);
        return true;
    }
}

internal sealed class VerifyPasswordResetCodeHandler(PasswordResetAccess access)
    : ICommandHandler<VerifyPasswordResetCode, Done>
{
    public Task<Result<Done>> HandleAsync(VerifyPasswordResetCode request, CancellationToken cancellationToken) =>
        access.WithCodeAsync(request.Email, request.Code, (_, _, _) => Task.CompletedTask, cancellationToken);
}

internal sealed class ResetPasswordHandler(
    PasswordResetAccess access, IPasswordResetCodeRepository codes, IRefreshTokenRepository refreshTokens,
    IPasswordHasher hasher, IAuditTrail audit, TimeProvider clock) : ICommandHandler<ResetPassword, Done>
{
    public Task<Result<Done>> HandleAsync(ResetPassword request, CancellationToken cancellationToken) =>
        access.WithCodeAsync(request.Email, request.Code, async (user, code, token) =>
        {
            user.ResetPassword(hasher.Hash(request.NewPassword));
            codes.Remove(code);
            foreach (var refreshToken in await refreshTokens.GetUnrevokedAsync(user.UserId, token))
            {
                refreshToken.Revoke(clock.GetUtcNow().UtcDateTime);
            }

            audit.Record("PASSWORD_RESET", AuditCategory.Admin, user.UserId, user.UserId);
        }, cancellationToken);
}

/// <summary>Checks the code for both steps that need it, and counts the wrong ones.</summary>
internal sealed class PasswordResetAccess(
    IUserRepository users, IPasswordResetCodeRepository codes, IPasswordHasher hasher, IAuditTrail audit,
    IUnitOfWork unitOfWork, PasswordResetPolicy policy, TimeProvider clock)
{
    // One message for every reason, so that it does not tell which accounts exist.
    private static readonly Error Refused = Error.Validation(
        [new("code", "الكود غير صحيح أو انتهت صلاحيته")]);

    /// <summary>
    /// Staff only, because a student code never changes. The address must be verified, or a typing mistake in an
    /// account would hand it to a stranger.
    /// </summary>
    public static bool IsAllowed(User user) =>
        user is { IsActive: true, EmailVerifiedAt: not null } && !user.HasRole(RoleName.Student);

    public async Task<Result<Done>> WithCodeAsync(
        string email, string code, Func<User, PasswordResetCode, CancellationToken, Task> work,
        CancellationToken cancellationToken)
    {
        if (await users.GetByEmailAsync(email, cancellationToken) is not { } found)
        {
            hasher.Hash(code);
            return Refused;
        }

        Result<Done> result = Refused;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // The lock makes simultaneous guesses wait for each other, so each one is counted.
            var user = await users.GetForUpdateAsync(found.UserId, token);
            var current = await codes.GetAsync(user.UserId, token);
            if (current is null || !IsAllowed(user)
                || !current.IsUsableAt(clock.GetUtcNow().UtcDateTime, policy.MaxAttempts))
            {
                hasher.Hash(code);
                return;
            }

            if (hasher.Verify(current.CodeHash, code))
            {
                await work(user, current, token);
                result = new Done();
            }
            else
            {
                current.RecordFailure();
                audit.Record("PASSWORD_RESET_FAILED", AuditCategory.Admin, user.UserId);
            }

            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return result;
    }
}
