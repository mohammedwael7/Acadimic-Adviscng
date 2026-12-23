using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;

namespace AcademicAdvising.Application.Registration;

/// <summary>Records who acted for a student and which exception was used, together with the action itself.</summary>
internal sealed class RegistrationJournal(IRegistrationStore store, IRequestContext context, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>Does nothing when the student acts alone.</summary>
    public void OnBehalf(string action, RegistrationRequest request, Student student)
    {
        if (request.Mode == RequestMode.Assisted)
        {
            Audit(action, nameof(RegistrationRequest), request.RequestId, AuditCategory.OnBehalf, student,
                request.AssistReason!);
        }
    }

    public void OverrideUsed(RuleOverride used, Student student) => Audit(
        "OVERRIDE_USED", nameof(RuleOverride), used.OverrideId, AuditCategory.Override, student, used.DecisionRef);

    /// <summary>Tells the student that somebody else registered the courses.</summary>
    public void TellStudent(RegistrationRequest request, Student student)
    {
        if (request.Mode == RequestMode.Assisted)
        {
            store.Add(Notification.InApp(student.UserId, new(
                "REGISTRATION_CONFIRMED", NotificationCategory.Registration, "تم تسجيل مقرراتك",
                $"سجل المرشد الأكاديمي مقرراتك بالنيابة عنك. السبب: {request.AssistReason}",
                $"REGISTRATION_CONFIRMED:{request.RequestId}", RelatedEntity: nameof(RegistrationRequest),
                RelatedEntityId: request.RequestId), Now));
        }
    }

    private void Audit(
        string action, string entity, int entityId, AuditCategory category, Student student, string reason) =>
        store.Add(new AuditLog(
            context.RequiredUserId(), action, entity, $"{entityId}", category, Now, student.UserId, reason,
            context.CorrelationId, ipAddress: context.IpAddress));
}
