using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;

namespace AcademicAdvising.Infrastructure.Security;

/// <summary>For work outside a web request, such as the data loader. The API registers its own.</summary>
internal sealed class NoRequestContext : IRequestContext
{
    public int? UserId => null;

    public IReadOnlySet<RoleName> Roles { get; } = new HashSet<RoleName>();

    public Guid? CorrelationId => null;

    public string? IpAddress => null;
}
