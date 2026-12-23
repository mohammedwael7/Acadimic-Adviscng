using AcademicAdvising.Domain.Auditing;

namespace AcademicAdvising.Application.Common.Security;

/// <summary>
/// Adds an audit entry to the current unit of work, so that it is saved together with the action or not at all.
/// Never pass a national id, a code, a password or a token.
/// </summary>
public interface IAuditTrail
{
    /// <param name="action">A short code such as LOGIN.</param>
    /// <param name="category">The kind of action.</param>
    /// <param name="affectedUserId">The user it happened to.</param>
    /// <param name="actorUserId">Who did it, when nobody is signed in yet. Otherwise the signed-in user.</param>
    void Record(string action, AuditCategory category, int affectedUserId, int? actorUserId = null);
}
