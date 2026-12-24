using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;

namespace AcademicAdvising.Application.Registration;

/// <summary>The registration period that is open now.</summary>
public sealed record GetCurrentRegistrationPeriod;

internal sealed class GetCurrentRegistrationPeriodHandler(
    RegistrationContext registration, IRequestContext context, IStudentRepository students,
    PeriodViewer viewer) : IQueryHandler<GetCurrentRegistrationPeriod, PeriodView>
{
    public async Task<Result<PeriodView>> HandleAsync(
        GetCurrentRegistrationPeriod request, CancellationToken cancellationToken)
    {
        var studentId = await students.GetIdByUserIdAsync(context.RequiredUserId(), cancellationToken);
        if (await registration.FindOpenPeriodAsync(studentId, null, cancellationToken) is not { } period)
        {
            return Error.NotFound("لا توجد فترة تسجيل مفتوحة الآن", "NO_OPEN_PERIOD");
        }

        return await viewer.ViewAsync(period, period.Semester, cancellationToken);
    }
}

/// <summary>Shows a period with the general limits, where it sets none of its own.</summary>
internal sealed class PeriodViewer(IAcademicRuleRepository rules)
{
    public async Task<PeriodView> ViewAsync(
        RegistrationPeriod period, Semester semester, CancellationToken cancellationToken)
    {
        var active = new RuleSet(await rules.GetActiveAsync(null, semester.SemesterId, cancellationToken));
        var isSummer = semester.Term == Term.Summer;
        return new(
            period.PeriodId, semester.SemesterId, semester.AcademicYear, semester.Term, period.PeriodType,
            period.ScheduledOpenAt, period.ScheduledCloseAt,
            period.MinCredits ?? (isSummer ? 0 : active.Int(AcademicRuleCodes.MinCreditLoad)),
            period.MaxCredits
                ?? active.Int(isSummer ? AcademicRuleCodes.SummerMaxCredits : AcademicRuleCodes.MaxCreditLoad),
            period.MaxCourses);
    }
}
