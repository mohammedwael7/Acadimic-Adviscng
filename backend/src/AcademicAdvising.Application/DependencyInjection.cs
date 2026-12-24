using System.Globalization;
using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Advisors;
using AcademicAdvising.Application.Auth;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.ImprovementPlans;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Application.Recommendations;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Application.Students;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Application;

public static class DependencyInjection
{
    /// <summary>Registers the use cases. A new handler or validator is found by itself.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // The people who read these messages are students and advisors, whatever the server's language is.
        ValidatorOptions.Global.LanguageManager.Culture = CultureInfo.GetCultureInfo("ar");
        services.AddScoped<IStudentScope, StudentScope>();
        services.AddScoped<SessionStarter>();
        services.AddScoped<CredentialCheck>();
        services.AddScoped<PasswordResetAccess>();
        services.AddScoped<MeetingAccess>();
        services.AddScoped<INotifier, Notifier>();
        services.AddScoped<RegistrationContext>();
        services.AddScoped<PeriodViewer>();
        services.AddScoped<RequestEditor>();
        services.AddScoped<RegistrationOverviewReader>();
        services.AddScoped<RegistrationJournal>();
        services.AddScoped<SystemPlan>();
        services.AddScoped<PlanAccess>();
        services.AddScoped<PlanStepChecker>();
        services.AddScoped<PlanJournal>();
        services.AddScoped<OutcomeWriter>();
        services.AddScoped<StudentRecordReader>();
        services.AddScoped<ProgressCalculator>();
        services.AddScoped<StudentRowReader>();
        return services.AddHandlersFrom(typeof(DependencyInjection).Assembly);
    }
}
