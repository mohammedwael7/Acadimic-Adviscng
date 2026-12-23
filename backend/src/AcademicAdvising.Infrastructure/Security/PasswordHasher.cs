using AcademicAdvising.Application.Common.Security;
using Microsoft.AspNetCore.Identity;

namespace AcademicAdvising.Infrastructure.Security;

/// <summary>ASP.NET Core Identity's hasher: PBKDF2 with a random salt, so equal codes have different hashes.</summary>
internal sealed class PasswordHasher : IPasswordHasher
{
    // Identity passes the user only for custom hashers. The default one ignores it.
    private static readonly object NoUser = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(NoUser, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(NoUser, passwordHash, password) != PasswordVerificationResult.Failed;
}
