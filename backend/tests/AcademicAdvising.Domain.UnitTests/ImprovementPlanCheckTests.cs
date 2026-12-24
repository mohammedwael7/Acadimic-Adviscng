using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Registration.Rules;
using static AcademicAdvising.Domain.UnitTests.AcademicCalculations;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

/// <summary>The system suggests five courses of 3 hours (201 to 205) to a student who may take 19 hours.</summary>
[Trait("Task", "T30.1")]
public sealed class ImprovementPlanCheckTests : RegistrationRulesTest
{
    private static (int, PlanChange?) Add(int course) => (course, PlanChange.Added);

    private static (int, PlanChange?) Remove(int course) => (course, PlanChange.Removed);

    private static (int, PlanChange?) Keep(int course) => (course, null);

    private static (string, int?)[] Problems(
        RegistrationFacts facts, int[] systemPlan, params (int CourseId, PlanChange? Change)[] steps) =>
        [.. ImprovementPlanCheck.Check(facts, systemPlan, [.. steps.Select(s => new CourseStep(s.CourseId, s.Change))], [], 2)
            .Select(f => (f.RuleCode, f.CourseId))];

    private static string[] WithOthers(CourseStep[] others, params CourseStep[] steps) =>
        [.. ImprovementPlanCheck.Check(Facts(), FifteenHours, steps, others, 2).Select(f => f.RuleCode)];

    [Fact]
    public void All_active_plans_share_the_limit()
    {
        CourseStep[] others =
            [new(204, PlanChange.Removed), new(206, PlanChange.Added), new(207, PlanChange.Added)];

        Assert.Contains("PLAN_CHANGE_LIMIT", WithOthers(others, new CourseStep(208, PlanChange.Added)));
        Assert.Empty(WithOthers(others, new CourseStep(205, PlanChange.Removed)));

        // The same change in two plans is one change, and the opposite one contradicts it.
        Assert.Empty(WithOthers(others, new CourseStep(206, PlanChange.Added)));
        Assert.Contains("DUPLICATE_CHANGE", WithOthers(others, new CourseStep(206, PlanChange.Removed)));
    }

    [Fact]
    public void All_active_plans_share_the_load() => Assert.Equal(["CREDIT_MAX"], WithOthers(
        [new(206, PlanChange.Added)], new CourseStep(207, PlanChange.Added)));

    [Fact]
    public void A_swap_and_a_step_about_a_suggested_course_are_fine() =>
        Assert.Empty(Problems(Facts(), FifteenHours, Remove(205), Add(206), Keep(201)));

    [Fact]
    public void Two_courses_can_be_swapped() =>
        Assert.Empty(Problems(Facts(), FifteenHours, Remove(204), Remove(205), Add(206), Add(207)));

    [Fact]
    public void A_third_added_or_removed_course_is_refused()
    {
        Assert.Contains(("PLAN_CHANGE_LIMIT", null),
            Problems(Facts(), [201, 202], Add(203), Add(204), Add(205)));
        Assert.Contains(("PLAN_CHANGE_LIMIT", null),
            Problems(Facts(), FifteenHours, Remove(203), Remove(204), Remove(205)));
    }

    [Fact]
    public void A_course_is_changed_once() => Assert.Contains(("DUPLICATE_CHANGE", 206),
        Problems(Facts(), FifteenHours, Add(206), Remove(206)));

    [Fact]
    public void Only_a_suggested_course_can_be_removed_and_only_another_one_added()
    {
        Assert.Equal([("NOT_IN_SYSTEM_PLAN", 206)], Problems(Facts(), FifteenHours, Remove(206)));
        Assert.Equal([("ALREADY_IN_SYSTEM_PLAN", 201)], Problems(Facts(), FifteenHours, Add(201)));
    }

    [Fact]
    public void A_course_outside_the_suggestions_must_be_marked_as_added() =>
        Assert.Equal([("NOT_IN_SYSTEM_PLAN", 206)], Problems(Facts(), FifteenHours, Keep(206)));

    [Fact]
    public void An_added_course_must_be_open_to_the_student()
    {
        var facts = With(Facts(), 206, c => c with { Prerequisites = [[207]] });

        Assert.Equal([("PREREQ", 206)], Problems(facts, FifteenHours, Add(206)));
        Assert.Equal([("ALREADY_PASSED", 101)], Problems(facts, FifteenHours, Add(101)));
        Assert.Equal([("LEVEL", 301)], Problems(facts, FifteenHours, Add(301)));
    }

    [Fact]
    public void A_course_with_an_awaited_result_is_not_added()
    {
        var facts = Facts() with { AwaitedCourseIds = new HashSet<int> { 206 } };

        Assert.Equal([("NOT_AVAILABLE_NOW", 206)], Problems(facts, FifteenHours, Add(206)));
    }

    [Fact]
    public void The_new_load_stays_inside_the_limits()
    {
        var facts = Facts() with { Cgpa = 0.9m };

        Assert.Equal([("CREDIT_MAX", null)], Problems(facts, [201, 202, 203, 204], Add(205)));
        Assert.Empty(Problems(facts, [201, 202, 203, 204], Remove(204), Add(205)));
    }

    [Fact]
    public void Removing_courses_does_not_leave_too_few_hours() =>
        Assert.Equal([("CREDIT_MIN", null)], Problems(Facts(), FifteenHours, Remove(205)));

    [Fact]
    public void A_suggestion_that_was_already_too_small_can_still_be_swapped() =>
        Assert.Empty(Problems(Facts(), [201, 202], Remove(202), Add(203)));

    [Fact]
    public void The_summer_has_its_own_limit()
    {
        var facts = Facts(Term.Summer) with { FailedCourseIds = Courses(201, 4) };

        Assert.Equal([("SUMMER_ELIGIBLE", null)], Problems(facts, [201, 202], Add(203)));
        Assert.Empty(Problems(facts, [201, 202], Remove(202), Add(203)));
    }

    [Fact]
    public void A_registered_course_and_a_closed_period_do_not_matter()
    {
        var facts = Facts() with
        {
            Period = new(PeriodType.Regular, IsOpen: false),
            RegisteredCredits = new Dictionary<int, byte> { [206] = 3 },
        };

        Assert.Empty(Problems(facts, FifteenHours, Remove(205), Add(206)));
    }
}

[Trait("Task", "T30.1")]
public sealed class ImprovementPlanEditTests
{
    [Fact]
    public void An_active_plan_can_be_revised()
    {
        var plan = new ImprovementPlan(1, 1, "هدف", Today, warningId: 1);

        plan.Revise("هدف جديد", "سبب", Today.AddDays(1), Today.AddDays(9));

        Assert.Equal(("هدف جديد", "سبب", Today.AddDays(1), Today.AddDays(9)),
            (plan.Goals, plan.Rationale, plan.StartDate, plan.TargetDate));
        AssertRefused("INVALID_VALUE", () => plan.Revise("هدف", null, Today, Today.AddDays(-1)));
    }

    [Fact]
    public void Only_a_closed_plan_gets_a_corrected_outcome_and_it_stays_closed()
    {
        var plan = new ImprovementPlan(1, 1, "هدف", Today, warningId: 1);
        AssertRefused("INVALID_STATE", () => plan.CorrectOutcome(ImprovementPlanStatus.Completed, "نتيجة"));
        plan.Cancel("أُغلقت بالخطأ", Now);

        plan.CorrectOutcome(ImprovementPlanStatus.Completed, "تحسن المعدل");

        Assert.Equal((ImprovementPlanStatus.Completed, "تحسن المعدل", Now), (plan.Status, plan.OutcomeNote, plan.ClosedAt));
        AssertRefused("INVALID_VALUE", () => plan.CorrectOutcome(ImprovementPlanStatus.Active, "نتيجة"));
    }

    [Fact]
    public void A_closed_plan_cannot_be_revised()
    {
        var plan = new ImprovementPlan(1, 1, "هدف", Today, warningId: 1);
        plan.Cancel("تغير المسار", Now);

        AssertRefused("INVALID_STATE", () => plan.Revise("هدف", null, Today, null));
    }
}
