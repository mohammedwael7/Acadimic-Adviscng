namespace AcademicAdvising.Application.Common.Security;

/// <summary>One-way hashing of staff passwords and student codes.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}
