using System.Globalization;
using AcademicAdvising.Api.Observability;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Security;

namespace AcademicAdvising.Api.Auth;

internal sealed class HttpRequestContext(IHttpContextAccessor accessor) : IRequestContext
{
    private HttpContext Http =>
        accessor.HttpContext ?? throw new InvalidOperationException("There is no request at this point.");

    public int? UserId => Http.User.FindFirst(TokenClaims.UserId) is { } claim
        ? int.Parse(claim.Value, CultureInfo.InvariantCulture)
        : null;

    public IReadOnlySet<RoleName> Roles =>
        Http.User.FindAll(TokenClaims.Role).Select(c => Enum.Parse<RoleName>(c.Value)).ToHashSet();

    public Guid? CorrelationId => CorrelationIdMiddleware.Of(Http);

    public string? IpAddress => Http.Connection.RemoteIpAddress?.ToString();
}
