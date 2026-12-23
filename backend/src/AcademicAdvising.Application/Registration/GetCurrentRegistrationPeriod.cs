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
    IAcademicRuleRepository rules) : IQueryHandler<GetCurrentRegistrationPeriod, PeriodView>
{
    public async Task<Result<PeriodView>> HandleAsync(
        GetCurrentRegistrationPeriod request, CancellationToken cancellationToken)
    {
        var studentId = await students.GetIdByUserIdAsync(context.RequiredUserId(), cancellationToken);
        if (await registration.FindOpenPeriodAsync(studentId, null, cancellationToken) is not { } period)
        {
            return Error.NotFound("لا توجد فترة تسجيل مفتوحة الآن", "NO_OPEN_PERIOD");
        }

        var active = new RuleSet(await rules.GetActiveAsync(null, period.SemesterId, cancellationToken));
        var isSummer = period.Semester.Term == Term.Summer;
        return new PeriodView(
            period.PeriodId, period.SemesterId, period.Semester.AcademicYear, period.Semester.Term, period.PeriodType,
            period.ScheduledOpenAt, period.ScheduledCloseAt,
            period.MinCredits ?? (isSummer ? 0 : active.Int(AcademicRuleCodes.MinCreditLoad)),
            period.MaxCredits
                ?? active.Int(isSummer ? AcademicRuleCodes.SummerMaxCredits : AcademicRuleCodes.MaxCreditLoad),
            period.MaxCourses);
    }
}
