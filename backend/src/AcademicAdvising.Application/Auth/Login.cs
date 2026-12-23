using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Identity;
using FluentValidation;

namespace AcademicAdvising.Application.Auth;

/// <summary>A student signs in with the national id and the student code (DEC-07).</summary>
public sealed record StudentLogin(string NationalId, string StudentCode);

/// <summary>Staff sign in with the university email and a password (DEC-08).</summary>
public sealed record StaffLogin(string Email, string Password);

internal sealed class StudentLoginValidator : AbstractValidator<StudentLogin>
{
    public StudentLoginValidator()
    {
        RuleFor(r => r.NationalId).IsNationalId();
        RuleFor(r => r.StudentCode).NotEmpty().MaximumLength(20).WithName("كود الطالب");
    }
}

internal sealed class StaffLoginValidator : AbstractValidator<StaffLogin>
{
    public StaffLoginValidator()
    {
        RuleFor(r => r.Email).NotEmpty().MaximumLength(256).WithName("البريد الجامعي");
        RuleFor(r => r.Password).NotEmpty().MaximumLength(PasswordRules.MaxLength).WithName("كلمة المرور");
    }
}

internal sealed class StudentLoginHandler(IStudentRepository students, CredentialCheck check)
    : ICommandHandler<StudentLogin, AuthSession>
{
    public async Task<Result<AuthSession>> HandleAsync(StudentLogin request, CancellationToken cancellationToken)
    {
        var student = await students.GetByNationalIdAsync(request.NationalId, cancellationToken);
        return await check.SignInAsync(
            student?.UserId, user => user.HasRole(RoleName.Student), request.StudentCode.Trim(), cancellationToken);
    }
}

internal sealed class StaffLoginHandler(IUserRepository users, CredentialCheck check)
    : ICommandHandler<StaffLogin, AuthSession>
{
    public async Task<Result<AuthSession>> HandleAsync(StaffLogin request, CancellationToken cancellationToken)
    {
        // Students have an email too, but their only way in is the national id.
        var user = await users.GetByEmailAsync(request.Email, cancellationToken);
        return await check.SignInAsync(
            user?.UserId, found => !found.HasRole(RoleName.Student), request.Password, cancellationToken);
    }
}

/// <summary>The part that both logins share: compare the secret, count failures, lock, and start a session.</summary>
internal sealed class CredentialCheck(
    IUserRepository users, IPasswordHasher hasher, SessionStarter sessions, IAuditTrail audit, IUnitOfWork unitOfWork,
    AuthPolicy policy, TimeProvider clock)
{
    // One message for every reason, so that it does not tell which accounts exist or are locked (FR-AUTH-04).
    private static readonly Error Refused = Error.Unauthorized(
        "بيانات الدخول غير صحيحة، أو الحساب مقفل مؤقتًا بسبب تكرار المحاولة", "LOGIN_FAILED");

    public async Task<Result<AuthSession>> SignInAsync(
        int? userId, Func<User, bool> mayUseThisLogin, string secret, CancellationToken cancellationToken)
    {
        if (userId is null)
        {
            SpendTheSameTime(secret);
            return Refused;
        }

        Result<AuthSession> result = Refused;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // The lock makes simultaneous guesses wait for each other, so each one is counted.
            var user = await users.GetForUpdateAsync(userId.Value, token);
            result = SignIn(user, mayUseThisLogin, secret);
            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return result;
    }

    private Result<AuthSession> SignIn(User user, Func<User, bool> mayUseThisLogin, string secret)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (!user.IsActive || user.IsLockedAt(now) || !mayUseThisLogin(user))
        {
            SpendTheSameTime(secret);
            return Refused;
        }

        if (!hasher.Verify(user.PasswordHash, secret))
        {
            CountFailure(user, now);
            return Refused;
        }

        user.RecordSuccessfulLogin(now);
        audit.Record("LOGIN", AuditCategory.Admin, user.UserId, user.UserId);
        return sessions.Start(user, now, now + policy.SessionLifetime);
    }

    public void CountFailure(User user, DateTime now)
    {
        user.RecordFailedLogin(now, policy.MaxFailedLogins, policy.LockDuration);
        audit.Record("LOGIN_FAILED", AuditCategory.Admin, user.UserId);
        if (user.IsLockedAt(now))
        {
            audit.Record("ACCOUNT_LOCKED", AuditCategory.Admin, user.UserId);
        }
    }

    // Hashing is slow on purpose. Skipping it would make an unknown account answer faster than a known one.
    private void SpendTheSameTime(string secret) => hasher.Hash(secret);
}
