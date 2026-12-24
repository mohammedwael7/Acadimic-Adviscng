using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Auditing;
using FluentValidation;

namespace AcademicAdvising.Application.Registration;

/// <summary>Opens the registration again after its period ended, for the students who came late.</summary>
/// <param name="SemesterId">Null means the semester in progress.</param>
/// <param name="ClosesAt">When it ends, with its time zone.</param>
/// <param name="Reason">For the audit log.</param>
public sealed record ReopenRegistration(int? SemesterId, DateTime? ClosesAt, string? Reason);

/// <summary>Ends an open period before its time.</summary>
public sealed record CloseRegistration(int PeriodId);

internal sealed class ReopenRegistrationValidator : AbstractValidator<ReopenRegistration>
{
    public ReopenRegistrationValidator(TimeProvider clock)
    {
        RuleFor(r => r.ClosesAt).IsFutureTime(clock);
        RuleFor(r => r.Reason).NotEmpty().MaximumLength(300).WithName("السبب");
    }
}

/// <summary>
/// A period that ended stays as it was. The new one is a Late period (Art. 13-3), so the students of the two can
/// always be told apart. It is open to every student.
/// </summary>
internal sealed class ReopenRegistrationHandler(
    IRegistrationReader reader, IRegistrationStore store, PeriodViewer viewer, IRequestContext context,
    IUnitOfWork unitOfWork, TimeProvider clock) : ICommandHandler<ReopenRegistration, PeriodView>
{
    public async Task<Result<PeriodView>> HandleAsync(ReopenRegistration command, CancellationToken cancellationToken)
    {
        var semester = command.SemesterId is { } id
            ? await reader.GetSemesterAsync(id, cancellationToken)
            : await reader.GetRunningSemesterAsync(cancellationToken);
        if (semester is null)
        {
            return Error.NotFound("الفصل الدراسي غير موجود");
        }

        if (semester.Status == SemesterStatus.Closed)
        {
            return Error.Conflict("الفصل الدراسي مغلق", "SEMESTER_CLOSED");
        }

        var (now, closesAt) = (clock.GetUtcNow().UtcDateTime, command.ClosesAt!.Value.ToUniversalTime());
        if (DateOnly.FromDateTime(closesAt) > semester.EndDate)
        {
            return Error.Conflict("التسجيل يجب أن ينتهي قبل نهاية الفصل الدراسي", "AFTER_SEMESTER_END");
        }

        var open = await reader.GetOpenPeriodsAsync(semester.SemesterId, now, cancellationToken);
        if (open.Any(p => p.PeriodType != PeriodType.AddDrop))
        {
            return Error.Conflict("التسجيل مفتوح بالفعل في هذا الفصل", "PERIOD_ALREADY_OPEN");
        }

        var userId = context.RequiredUserId();
        var period = new RegistrationPeriod(semester.SemesterId, PeriodType.Late, now, closesAt);
        period.Open(userId);
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            store.Add(period);
            await unitOfWork.SaveChangesAsync(token);
            store.Add(PeriodAudit.Entry("REGISTRATION_REOPENED", period, context, now, command.Reason));
            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return await viewer.ViewAsync(period, semester, cancellationToken);
    }
}

internal sealed class CloseRegistrationHandler(
    IRegistrationStore store, IRequestContext context, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<CloseRegistration, Done>
{
    public async Task<Result<Done>> HandleAsync(CloseRegistration command, CancellationToken cancellationToken)
    {
        if (await store.GetPeriodAsync(command.PeriodId, cancellationToken) is not { } period)
        {
            return Error.NotFound("فترة التسجيل غير موجودة");
        }

        if (period.State != PeriodState.Open)
        {
            return Error.Conflict("فترة التسجيل غير مفتوحة", "PERIOD_NOT_OPEN");
        }

        period.Close(context.RequiredUserId());
        store.Add(PeriodAudit.Entry("REGISTRATION_CLOSED", period, context, clock.GetUtcNow().UtcDateTime));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}

internal static class PeriodAudit
{
    public static AuditLog Entry(
        string action, RegistrationPeriod period, IRequestContext context, DateTime now, string? reason = null) =>
        new(context.RequiredUserId(), action, nameof(RegistrationPeriod), $"{period.PeriodId}", AuditCategory.Admin,
            now, reason: reason, correlationId: context.CorrelationId, ipAddress: context.IpAddress);
}
