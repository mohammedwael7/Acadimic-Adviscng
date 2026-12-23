using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration.Rules;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>The rules on facts that come from the real database.</summary>
[Trait("Task", "T08.1")]
public sealed class EligibleCoursesTests(SqlServerFixture fixture) : DatabaseTest(fixture)
{
    private static readonly DateTime RealNow = DateTime.UtcNow;

    private IRegistrationReader Reader => Get<IRegistrationReader>();

    private async Task<(RegistrationScenario, Student)> StartAsync(
        Term term = Term.First, PeriodType period = PeriodType.Regular)
    {
        var scenario = await RegistrationScenario.CreateAsync(Db, RealNow, term, period);
        var student = await StudentAsync(scenario.Semester);
        await scenario.JoinAsync(student, await AdvisorAsync());
        return (scenario, student);
    }

    private async Task<CourseFacts> FactsAsync(Student student, RegistrationScenario scenario, Course course) =>
        (await Reader.GetCoursesAsync(
            student.StudentId, scenario.Semester, [course.CourseId], Token))[course.CourseId];

    [Fact]
    public async Task The_offer_counts_the_seats_that_are_taken()
    {
        var (scenario, student) = await StartAsync();
        var course = scenario.Courses[0];
        await scenario.OfferAsync(course, capacity: 2);

        Assert.Equal(2, (await FactsAsync(student, scenario, course)).Offer!.SeatsLeft);
        var enrollment = await scenario.RegisterAsync(student, course);
        Assert.Equal(1, (await FactsAsync(student, scenario, course)).Offer!.SeatsLeft);
        enrollment.Drop();
        await Db.SaveChangesAsync(Token);
        Assert.Equal(2, (await FactsAsync(student, scenario, course)).Offer!.SeatsLeft);
        await scenario.OfferAsync(course, active: false);
        Assert.Null((await FactsAsync(student, scenario, course)).Offer);
    }

    [Fact]
    public async Task Hours_and_prerequisites_come_from_the_students_plan_and_not_from_the_catalog()
    {
        var (scenario, student) = await StartAsync();
        var (course, first, second, third) =
            (scenario.Courses[0], scenario.Courses[1], scenario.Courses[2], scenario.Courses[3]);
        var outside = await scenario.AddOutsideCourseAsync();
        await SaveAsync(new CoursePrerequisite(course.CourseId, outside.CourseId, scenario.Semester.SemesterId));
        await scenario.RequireAsync(course, first, second);
        await scenario.RequireAsync(course, third);
        await scenario.ChangePlanAsync(plan => plan.NoteUnknownPrerequisites(course.CourseId, "ف999"));
        var row = await Db.StudyPlanCourses.SingleAsync(
            c => c.StudyPlanId == scenario.Plan.StudyPlanId && c.CourseId == course.CourseId, Token);
        Db.Entry(row).Property(c => c.CreditHours).CurrentValue = 4;
        await Db.SaveChangesAsync(Token);

        var facts = await FactsAsync(student, scenario, course);

        Assert.Equal((4, "ف999"), (facts.CreditHours, facts.UnknownPrerequisites));
        Assert.Equal([[first.CourseId, second.CourseId], [third.CourseId]],
            facts.Prerequisites.Select(oneOf => oneOf.Order().ToArray()).OrderByDescending(g => g.Length));
        Assert.Equal((3, 0), ((await FactsAsync(student, scenario, outside)).CreditHours,
            (await FactsAsync(student, scenario, outside)).Prerequisites.Count));
    }

    [Fact]
    public async Task The_average_comes_from_the_last_semester_before_this_one()
    {
        var (scenario, student) = await StartAsync();
        Assert.Equal(new(true, null, null), await Reader.GetStandingAsync(student.StudentId, scenario.Semester, Token));

        var past = await scenario.AddPastResultAsync(
            student, scenario.Courses[0], passed: false, cgpa: 0.8m, StandingCode.Warning);

        Assert.Equal(new(true, 0.8m, StandingCode.Warning),
            await Reader.GetStandingAsync(student.StudentId, scenario.Semester, Token));
        Assert.Null((await Reader.GetStandingAsync(student.StudentId, past, Token)).Cgpa);
        Assert.Equal([scenario.Courses[0].CourseId], await Reader.GetFailedCourseIdsAsync(student.StudentId, Token));
    }

    [Fact]
    public async Task An_exception_counts_while_it_works_or_a_registered_course_relies_on_it()
    {
        var (scenario, student) = await StartAsync();
        var (id, semesterId) = (student.StudentId, scenario.Semester.SemesterId);
        var active = await SaveAsync(NewOverride());
        var used = await SaveAsync(NewOverride());
        used.Use(RealNow);
        var revoked = await SaveAsync(NewOverride());
        revoked.Revoke();
        await SaveAsync(new RuleOverride(id, semesterId, RegistrationRuleCodes.CreditMax, "سبب", "قرار", student.UserId,
            RealNow.AddDays(-2), RealNow.AddDays(-1)));
        await Db.SaveChangesAsync(Token);

        Assert.Equal([active.OverrideId], await IdsAsync());

        var enrollment = await scenario.RegisterAsync(student, scenario.Courses[0]);
        Db.Entry(enrollment).Property(e => e.OverrideId).CurrentValue = used.OverrideId;
        await Db.SaveChangesAsync(Token);
        Assert.Equal([used.OverrideId, active.OverrideId], await IdsAsync());

        RuleOverride NewOverride() => new(
            id, semesterId, RegistrationRuleCodes.CreditMax, "سبب", "قرار", student.UserId, RealNow.AddMinutes(-5));

        async Task<IEnumerable<int>> IdsAsync() =>
            (await Reader.GetOverridesAsync(id, semesterId, RealNow, Token)).Select(o => o.OverrideId);
    }

    [Fact]
    public async Task Suggestions_are_the_systems_plan_and_the_courses_the_advisor_added()
    {
        var (scenario, student) = await StartAsync();
        var (id, semesterId) = (student.StudentId, scenario.Semester.SemesterId);
        Assert.Null(await Reader.GetSuggestedCourseIdsAsync(id, semesterId, Token));

        var set = new CourseRecommendationSet(id, semesterId, RealNow);
        set.AddItem(scenario.Courses[0].CourseId, RecommendationKind.Mandatory, 1, "PLAN");
        await SaveAsync(set);
        var advisor = await AdvisorAsync();
        var warning = await SaveAsync(new AcademicWarning(id, semesterId, 1, WarningReason.LowCgpa, 0.9m, RealNow));
        var plan = new ImprovementPlan(id, advisor.AdvisorId, "هدف", Today, warning.WarningId);
        plan.AddCourseChange(ImprovementAction.RepeatCourse, "سبب", scenario.Courses[1].CourseId, semesterId,
            PlanChange.Added, maxPerChange: 2);
        plan.AddCourseChange(ImprovementAction.AdjustLoad, "سبب", scenario.Courses[2].CourseId, semesterId,
            PlanChange.Removed, maxPerChange: 2);
        await SaveAsync(plan);

        Assert.Equal([scenario.Courses[0].CourseId, scenario.Courses[1].CourseId],
            (await Reader.GetSuggestedCourseIdsAsync(id, semesterId, Token))!.Order());
    }

    [Fact]
    public async Task Only_a_period_that_is_open_at_this_moment_counts()
    {
        var (scenario, _) = await StartAsync();
        var semesterId = scenario.Semester.SemesterId;

        Assert.Equal(scenario.Period.PeriodId,
            Assert.Single(await Reader.GetOpenPeriodsAsync(semesterId, RealNow, Token)).PeriodId);
        Assert.Empty(await Reader.GetOpenPeriodsAsync(semesterId, RealNow.AddDays(-2), Token));
        Assert.Empty(await Reader.GetOpenPeriodsAsync(semesterId, RealNow.AddDays(5), Token));
    }
}
