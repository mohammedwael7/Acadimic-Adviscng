using AcademicAdvising.Domain.Identity;

namespace AcademicAdvising.Application.Common.Security;

/// <summary>
/// Who is asking and from where. The API fills it from the access token. Elsewhere, such as in the data loader,
/// nobody is signed in.
/// </summary>
public interface IRequestContext
{
    /// <summary>Null when nobody is signed in.</summary>
    int? UserId { get; }

    IReadOnlySet<RoleName> Roles { get; }

    /// <summary>The id that is also on the log lines of the request.</summary>
    Guid? CorrelationId { get; }

    string? IpAddress { get; }
}

public static class RequestContextExtensions
{
    /// <summary>For use cases that the API opens to signed-in users only.</summary>
    public static int RequiredUserId(this IRequestContext context) =>
        context.UserId ?? throw new InvalidOperationException("This use case needs a signed-in user.");
}
