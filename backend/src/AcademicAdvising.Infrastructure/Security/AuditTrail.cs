using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Persistence;

namespace AcademicAdvising.Infrastructure.Security;

internal sealed class AuditTrail(AppDbContext context, IRequestContext request, TimeProvider clock) : IAuditTrail
{
    public void Record(string action, AuditCategory category, int affectedUserId, int? actorUserId = null) =>
        context.AuditLogs.Add(new AuditLog(
            request.UserId ?? actorUserId, action, nameof(User), affectedUserId.ToString(), category,
            clock.GetUtcNow().UtcDateTime, affectedUserId, correlationId: request.CorrelationId,
            ipAddress: request.IpAddress));
}
