using System.Net.Mail;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Identity;

/// <summary>
/// Login account for every role. There is no self sign-up: accounts come from college data or an Admin.
/// </summary>
public sealed class User : IAuditable
{
    private readonly List<UserRole> _userRoles = [];

    private User() { }

    public int UserId { get; private set; }
    public string Email { get; private set; } = null!;

    /// <summary>Staff: hash of the password. Student: hash of the student code.</summary>
    public string PasswordHash { get; private set; } = null!;

    public string FullNameAr { get; private set; } = null!;
    public string? FullNameEn { get; private set; }
    public string? PhoneNumber { get; private set; }
    public DateTime? EmailVerifiedAt { get; private set; }
    public bool NotifyByEmail { get; private set; } = true;
    public bool MustChangePassword { get; private set; } = true;
    public byte FailedLoginCount { get; private set; }
    public DateTime? LockedUntil { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime? LastLoginAt { get; private set; }
    public string? PhotoRef { get; private set; }
    public string? AlternateEmail { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public IReadOnlyCollection<UserRole> UserRoles => _userRoles;

    /// <summary>Creates a staff account with a temporary password that must be changed at first login.</summary>
    public static User CreateStaff(
        string email, string passwordHash, string fullNameAr, RoleName role, DateTime now, string? fullNameEn = null)
    {
        Guard.That(role != RoleName.Student, Guard.InvalidValue, "A staff account cannot have the Student role.");
        return Create(email, passwordHash, fullNameAr, fullNameEn, role, now, mustChangePassword: true);
    }

    /// <summary>Creates a student account. The code is the password and never changes.</summary>
    public static User CreateStudent(
        string email, string studentCodeHash, string fullNameAr, DateTime now, string? fullNameEn = null) =>
        Create(email, studentCodeHash, fullNameAr, fullNameEn, RoleName.Student, now, mustChangePassword: false);

    private static User Create(
        string email, string passwordHash, string fullNameAr, string? fullNameEn, RoleName role, DateTime now,
        bool mustChangePassword)
    {
        var user = new User
        {
            Email = ValidEmail(email, nameof(Email)),
            PasswordHash = Guard.Required(passwordHash, 512, nameof(PasswordHash)),
            FullNameAr = Guard.Required(fullNameAr, 150, nameof(FullNameAr)),
            FullNameEn = Guard.Optional(fullNameEn, 150, nameof(FullNameEn)),
            MustChangePassword = mustChangePassword,
        };
        user._userRoles.Add(new UserRole(role, Guard.Utc(now, nameof(now))));
        return user;
    }

    /// <summary>Requires <see cref="UserRoles"/> to be loaded.</summary>
    public bool HasRole(RoleName role) => _userRoles.Any(r => r.RoleId == (int)role);

    /// <summary>Adds a staff role. A student account stays a student account, and the reverse.</summary>
    public void AssignRole(RoleName role, DateTime now)
    {
        Guard.That(!HasRole(role), "ROLE_ALREADY_ASSIGNED", $"The user already has the role {role}.");
        Guard.That(role != RoleName.Student && !HasRole(RoleName.Student), Guard.InvalidValue,
            "The Student role cannot be combined with a staff role.");
        _userRoles.Add(new UserRole(role, Guard.Utc(now, nameof(now))));
    }

    public void ChangePassword(string newPasswordHash)
    {
        // Without the roles we cannot tell a student from staff, so an unloaded user must not pass.
        Guard.That(_userRoles.Count > 0, "ROLES_NOT_LOADED", "Load the user's roles before changing the password.");
        Guard.That(!HasRole(RoleName.Student), "STUDENT_CODE_IMMUTABLE", "The student code cannot be changed.");
        PasswordHash = Guard.Required(newPasswordHash, 512, nameof(PasswordHash));
        MustChangePassword = false;
    }

    /// <summary>For an owner who proved it with a code. The lock came from guessing the old password, so it ends.</summary>
    public void ResetPassword(string newPasswordHash)
    {
        ChangePassword(newPasswordHash);
        FailedLoginCount = 0;
        LockedUntil = null;
    }

    public bool IsLockedAt(DateTime now) => LockedUntil > now;

    /// <summary>The attempt limit and lock duration are settings (OQ-13), so the caller passes them.</summary>
    public void RecordFailedLogin(DateTime now, int maxAttempts, TimeSpan lockDuration)
    {
        Guard.InRange(maxAttempts, 1, byte.MaxValue, nameof(maxAttempts));
        Guard.Utc(now, nameof(now));
        FailedLoginCount++;
        if (FailedLoginCount >= maxAttempts)
        {
            LockedUntil = now + lockDuration;
            FailedLoginCount = 0;
        }
    }

    public void RecordSuccessfulLogin(DateTime now)
    {
        LastLoginAt = Guard.Utc(now, nameof(now));
        FailedLoginCount = 0;
        LockedUntil = null;
    }

    public void VerifyEmail(DateTime now) => EmailVerifiedAt = Guard.Utc(now, nameof(now));

    public void SetEmailNotifications(bool enabled) => NotifyByEmail = enabled;

    public void UpdateContact(string? phoneNumber, string? alternateEmail, string? photoRef)
    {
        PhoneNumber = Guard.Optional(phoneNumber, 20, nameof(PhoneNumber));
        AlternateEmail = string.IsNullOrWhiteSpace(alternateEmail)
            ? null
            : ValidEmail(alternateEmail, nameof(AlternateEmail));
        PhotoRef = Guard.Optional(photoRef, 300, nameof(PhotoRef));
    }

    public void CorrectName(string fullNameAr, string? fullNameEn)
    {
        FullNameAr = Guard.Required(fullNameAr, 150, nameof(FullNameAr));
        FullNameEn = Guard.Optional(fullNameEn, 150, nameof(FullNameEn));
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    private static string ValidEmail(string email, string field)
    {
        var value = Guard.Required(email, 256, field);
        Guard.That(MailAddress.TryCreate(value, out var parsed) && parsed.Address == value, Guard.InvalidValue,
            $"{field} is not a valid email address.");
        return value.ToLowerInvariant();
    }
}
