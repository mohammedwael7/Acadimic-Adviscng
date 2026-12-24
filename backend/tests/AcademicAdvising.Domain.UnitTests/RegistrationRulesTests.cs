using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;
using static AcademicAdvising.Domain.UnitTests.AcademicCalculations;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

/// <summary>
/// A Level 2 student who passed Level 1. The plan has ten courses of 3 hours in every level (201 to 210 and so
/// on), and the courses 901 to 903 of 2 hours are a choice of two. Everything is offered.
/// </summary>
public abstract class RegistrationRulesTest
{
    protected const int GroupId = 7;

    private static readonly CurriculumCourse[] Choices =
        [.. new[] { 901, 902, 903 }.Select(id => new CurriculumCourse(id, null, 2, "UNIV", GroupId))];

    private static readonly RuleSet LoadRules = RulesWith(
        Int(AcademicRuleCodes.MinCreditLoad, 14), Int(AcademicRuleCodes.MaxCreditLoad, 19),
        Int(AcademicRuleCodes.MaxCreditLoadLowCgpa, 14), Int(AcademicRuleCodes.ProbationCreditLoad, 14),
        Int(AcademicRuleCodes.LastSemesterExtraCredits, 3), Int(AcademicRuleCodes.SummerMaxCredits, 6),
        Int(AcademicRuleCodes.AddDropLastWeek, 1), Int(AcademicRuleCodes.TotalCredits, 126),
        new(AcademicRuleCodes.SummerOnlyForRetake, RuleValueType.Bool, "false", false));

    protected static readonly int[] FifteenHours = [201, 202, 203, 204, 205];

    protected static RegistrationFacts Facts(Term term = Term.First, PeriodType period = PeriodType.Regular)
    {
        var curriculum = Plan(extra: Choices, groups: [new(GroupId, 4, 2)]);
        return new()
        {
            Term = term,
            Period = new(period, IsOpen: true),
            AcademicLevel = 2,
            HasAdvisor = true,
            Cgpa = 2.5m,
            Standing = StandingCode.Good,
            Rules = LoadRules,
            Curriculum = curriculum,
            Courses = curriculum.Courses.ToDictionary(c => c.CourseId, c => new CourseFacts(
                c.CourseId, $"C{c.CourseId}", $"Course {c.CourseId}", c.CreditHours, new(c.CourseId, null, false), [])),
            PassedCourseIds = Courses(101, 10),
            FailedCourseIds = new HashSet<int>(),
            RegisteredCredits = new Dictionary<int, byte>(),
            Overrides = [],
        };
    }

    protected static RegistrationFacts With(RegistrationFacts facts, int course, Func<CourseFacts, CourseFacts> change)
    {
        var courses = facts.Courses.ToDictionary();
        courses[course] = change(courses.GetValueOrDefault(course) ?? new(course, $"C{course}", "x", 3, null, []));
        return facts with { Courses = courses };
    }

    protected static RuleOverride Exception(string code) => new(1, 1, code, "سبب", "قرار 1", 1, Now);

    /// <summary>The rules that refuse the request, with the course each one names.</summary>
    protected static (string, int?)[] Refusals(RegistrationFacts facts, params int[] courses) =>
        [.. RegistrationRules.Check(facts, courses).Findings
            .Where(f => f.Severity == ValidationSeverity.Fail).Select(f => (f.RuleCode, f.CourseId))];
}

[Trait("Task", "T08.1")]
public sealed class CourseEligibilityTests : RegistrationRulesTest
{
    private static string[] Reasons(RegistrationFacts facts, int course) =>
        [.. RegistrationRules.CheckCourse(facts, course).Select(f => f.RuleCode)];

    [Fact]
    public void An_offered_course_of_the_plan_and_the_level_is_eligible() => Assert.Empty(Reasons(Facts(), 201));

    [Fact]
    public void A_course_that_is_not_offered_is_refused() =>
        Assert.Equal(["OFFERED"], Reasons(With(Facts(), 201, c => c with { Offer = null }), 201));

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public void A_full_course_is_refused(int seatsLeft, int reasons) => Assert.Equal(reasons,
        Reasons(With(Facts(), 201, c => c with { Offer = new(1, seatsLeft, false) }), 201).Length);

    [Fact]
    public void A_course_outside_the_plan_is_refused() => Assert.Equal(["IN_CURRICULUM"],
        Reasons(With(Facts(), 555, c => c with { Offer = new(1, null, false) }), 555));

    [Fact]
    public void A_course_of_a_higher_level_is_refused_and_a_lower_one_is_not()
    {
        Assert.Equal(["LEVEL"], Reasons(Facts(), 301));
        Assert.Empty(Reasons(Facts() with { PassedCourseIds = new HashSet<int>() }, 101));
    }

    [Fact]
    public void A_university_course_has_no_level() =>
        Assert.Empty(Reasons(Facts() with { AcademicLevel = 1 }, 901));

    [Fact]
    public void A_passed_course_is_not_taken_again_and_a_failed_one_is()
    {
        var facts = Facts() with { FailedCourseIds = new HashSet<int> { 201 } };

        Assert.Equal(["ALREADY_PASSED"], Reasons(facts, 101));
        Assert.Empty(Reasons(facts, 201));
    }

    [Fact]
    public void Every_prerequisite_must_be_passed()
    {
        var facts = With(Facts(), 201, c => c with { Prerequisites = [[101], [102]] });

        Assert.Empty(Reasons(facts, 201));
        var reason = Assert.Single(RegistrationRules.CheckCourse(
            facts with { PassedCourseIds = new HashSet<int> { 101 } }, 201));
        Assert.Equal("PREREQ", reason.RuleCode);
        Assert.Contains("C102", reason.Message);
        Assert.DoesNotContain("C101", reason.Message);
    }

    [Fact]
    public void One_course_of_a_prerequisite_group_is_enough()
    {
        var facts = With(Facts(), 201, c => c with { Prerequisites = [[101, 102], [103]] });

        Assert.Empty(Reasons(facts with { PassedCourseIds = new HashSet<int> { 102, 103 } }, 201));
        var reason = Assert.Single(RegistrationRules.CheckCourse(
            facts with { PassedCourseIds = new HashSet<int> { 103 } }, 201));
        Assert.Contains("C101 أو C102", reason.Message);
        Assert.DoesNotContain("خطتك", reason.Message);
    }

    [Fact]
    public void A_prerequisite_outside_the_plan_is_named_in_the_reason()
    {
        var facts = With(With(Facts(), 555, c => c with { Title = "كيمياء" }),
            201, c => c with { Prerequisites = [[555]] });

        var reason = Assert.Single(RegistrationRules.CheckCourse(facts, 201));

        Assert.Equal(ValidationSeverity.Fail, reason.Severity);
        Assert.Contains("ليس في خطتك الدراسية: C555 (كيمياء)", reason.Message);
    }

    [Fact]
    public void A_prerequisite_that_the_regulations_never_define_is_a_warning()
    {
        var facts = With(Facts(), 201, c => c with { UnknownPrerequisites = "ف999" });

        var reason = Assert.Single(RegistrationRules.CheckCourse(facts, 201));

        Assert.Equal(("PREREQ", ValidationSeverity.Warning), (reason.RuleCode, reason.Severity));
        Assert.Contains("ف999", reason.Message);
        Assert.True(RegistrationRules.Check(facts, FifteenHours).CanConfirm);
    }

    [Fact]
    public void A_registered_course_is_not_registered_again() => Assert.Equal(["DUPLICATE"],
        Reasons(Facts() with { RegisteredCredits = new Dictionary<int, byte> { [201] = 3 } }, 201));

    [Fact]
    public void A_filled_choice_refuses_a_third_course()
    {
        var facts = Facts() with { PassedCourseIds = new HashSet<int> { 901 } };

        Assert.Empty(Reasons(facts, 902));
        Assert.Equal(["ELECTIVE_GROUP"],
            Reasons(facts with { RegisteredCredits = new Dictionary<int, byte> { [902] = 2 } }, 903));
    }

    [Fact]
    public void In_the_add_drop_week_a_single_course_is_judged_beside_the_registered_ones()
    {
        var facts = Facts(period: PeriodType.AddDrop) with
        {
            RegisteredCredits = new Dictionary<int, byte> { [901] = 2, [902] = 2 },
        };

        Assert.Equal(["ELECTIVE_GROUP"], Reasons(facts, 903));
        Assert.Equal(["DUPLICATE"], Reasons(facts, 901));
    }

    [Fact]
    public void In_the_summer_a_new_course_is_allowed_unless_the_offer_is_for_retakes()
    {
        var retakes = With(Facts(Term.Summer), 201, c => c with { Offer = new(1, null, OnlyForRetake: true) });

        Assert.Empty(Reasons(Facts(Term.Summer), 201));
        Assert.Equal(["SUMMER_ELIGIBLE"], Reasons(retakes, 201));
        Assert.Empty(Reasons(retakes with { FailedCourseIds = new HashSet<int> { 201 } }, 201));
    }

    [Fact]
    public void One_setting_limits_the_whole_summer_to_retakes()
    {
        var facts = Facts(Term.Summer);
        facts = facts with
        {
            Rules = RulesWith(Int(AcademicRuleCodes.SummerMaxCredits, 6), new AcademicRule(
                AcademicRuleCodes.SummerOnlyForRetake, RuleValueType.Bool, "true", false)),
        };

        Assert.Equal(["SUMMER_ELIGIBLE"], Reasons(facts, 201));
    }

    [Fact]
    public void The_first_group_of_rules_is_about_the_student()
    {
        var facts = Facts() with { HasAdvisor = false, Period = null };

        Assert.Equal(["NO_ADVISOR", "PERIOD_OPEN"], RegistrationRules.CheckStudent(facts).Select(f => f.RuleCode));
        Assert.Empty(Reasons(facts, 201));
        Assert.Empty(RegistrationRules.CheckStudent(Facts()));
    }
}

/// <summary>A refusal must not tell a result before the faculty publishes it (BR-PUB-02).</summary>
[Trait("Task", "T08.1")]
public sealed class HiddenReasonTests : RegistrationRulesTest
{
    private static readonly HashSet<int> NothingPassed = [];

    private const string AlreadyRegistered = "ALREADY_REGISTERED";

    /// <summary>A course that awaits its own result is "already registered". Any other one gets a general text.</summary>
    private static void IsHidden(RegistrationFacts facts, int course, int awaited, string reason)
    {
        Assert.Equal(reason, Assert.Single(RegistrationRules.CheckCourse(facts, course)).RuleCode);

        var hidden = Assert.Single(RegistrationRules.CheckCourse(
            facts with { AwaitedCourseIds = new HashSet<int> { awaited } }, course));

        var (code, message) = course == awaited
            ? (AlreadyRegistered, $"المقرر C{course} مسجل بالفعل")
            : ("NOT_AVAILABLE_NOW", $"المقرر C{course} غير متاح للتسجيل حاليًا");
        Assert.Equal((code, ValidationSeverity.Fail, message), (hidden.RuleCode, hidden.Severity, hidden.Message));
    }

    [Fact]
    public void A_pass() => IsHidden(Facts(), 101, awaited: 101, "ALREADY_PASSED");

    [Fact]
    public void A_failed_prerequisite() => IsHidden(
        With(Facts(), 201, c => c with { Prerequisites = [[101, 102]] }) with { PassedCourseIds = NothingPassed },
        201, awaited: 102, "PREREQ");

    [Fact]
    public void A_failed_prerequisite_that_is_repeated_in_the_same_term() => IsHidden(
        With(Facts(), 201, c => c with { Prerequisites = [[101]] }) with
        {
            PassedCourseIds = NothingPassed,
            RegisteredCredits = new Dictionary<int, byte> { [101] = 3 },
        },
        201, awaited: 101, "PREREQ_SAME_TERM");

    [Fact]
    public void A_passed_choice() => IsHidden(
        Facts() with { PassedCourseIds = new HashSet<int> { 901, 902 } }, 903, awaited: 902, "ELECTIVE_GROUP");

    [Fact]
    public void A_course_that_the_student_did_not_fail() => IsHidden(
        With(Facts(Term.Summer), 201, c => c with { Offer = new(1, null, OnlyForRetake: true) }),
        201, awaited: 201, "SUMMER_ELIGIBLE");

    [Fact]
    public void A_course_that_awaits_its_result_looks_the_same_after_a_pass_and_after_a_failure()
    {
        HashSet<int> awaited = [201];
        var failed = Facts() with { FailedCourseIds = awaited, AwaitedCourseIds = awaited };
        var passed = failed with
        {
            FailedCourseIds = NothingPassed,
            PassedCourseIds = Courses(101, 10).Append(201).ToHashSet(),
        };

        var refusal = Assert.Single(RegistrationRules.CheckCourse(failed, 201));

        Assert.Equal((AlreadyRegistered, ValidationSeverity.Fail), (refusal.RuleCode, refusal.Severity));
        Assert.Equal([refusal], RegistrationRules.CheckCourse(passed, 201));
        Assert.Equal(RegistrationRules.Check(passed, FifteenHours).Findings.ToHashSet(),
            RegistrationRules.Check(failed, FifteenHours).Findings.ToHashSet());
        Assert.Empty(RegistrationRules.CheckCourse(failed with { AwaitedCourseIds = NothingPassed }, 201));
    }

    [Fact]
    public void Another_awaited_result_hides_nothing()
    {
        var facts = With(Facts(), 201, c => c with { Prerequisites = [[555]] }) with
        {
            AwaitedCourseIds = new HashSet<int> { 102 },
        };

        Assert.Equal("ALREADY_PASSED", Assert.Single(RegistrationRules.CheckCourse(facts, 101)).RuleCode);
        Assert.Equal("PREREQ", Assert.Single(RegistrationRules.CheckCourse(facts, 201)).RuleCode);
    }

    [Fact]
    public void A_request_gives_no_hint_which_rule_refused()
    {
        var awaited = new HashSet<int> { 101, 102 };
        var passed = Facts() with { AwaitedCourseIds = awaited };
        var failed = With(passed, 101, c => c with { Prerequisites = [[102]] }) with { PassedCourseIds = NothingPassed };

        var afterPass = RegistrationRules.Check(passed, [101, .. FifteenHours]);
        var afterFailure = RegistrationRules.Check(failed, [101, .. FifteenHours]);

        Assert.False(afterPass.CanConfirm);
        Assert.Equal([(AlreadyRegistered, 101)], Refusals(passed, [101, .. FifteenHours]));
        Assert.DoesNotContain(afterPass.Findings, f => f.RuleCode is "ALREADY_PASSED" or "PREREQ");
        Assert.Equal(afterPass.Findings.ToHashSet(), afterFailure.Findings.ToHashSet());
    }
}

[Trait("Task", "T08.2")]
public sealed class CreditLoadTests : RegistrationRulesTest
{
    [Fact]
    public void Nineteen_hours_pass_and_twenty_do_not()
    {
        Assert.Empty(Refusals(Facts(), [.. FifteenHours, 901, 902]));
        Assert.Equal([("CREDIT_MAX", null)], Refusals(Facts(), [.. FifteenHours, 206, 901]));
    }

    [Fact]
    public void Fourteen_hours_pass_and_thirteen_do_not()
    {
        Assert.Empty(Refusals(Facts(), 201, 202, 203, 204, 901));
        Assert.Equal([("CREDIT_MIN", null)], Refusals(Facts(), 201, 202, 203, 901, 902));
    }

    [Theory]
    [InlineData(0.99, StandingCode.Warning, 14)]
    [InlineData(1.00, StandingCode.Good, 19)]
    [InlineData(1.20, StandingCode.Probation, 14)]
    public void A_low_average_or_probation_allows_fourteen_hours(double cgpa, StandingCode standing, int max) =>
        Assert.Equal((14, max), CreditLimits.Of(Facts() with { Cgpa = (decimal)cgpa, Standing = standing }));

    [Fact]
    public void A_new_student_has_no_average_and_the_normal_limit() =>
        Assert.Equal((14, 19), CreditLimits.Of(Facts() with { Cgpa = null, Standing = null }));

    [Fact]
    public void A_period_may_set_its_own_limits_but_not_lift_the_one_of_a_low_average()
    {
        var facts = Facts() with { Period = new(PeriodType.Late, true, MinCredits: 6, MaxCredits: 17) };

        Assert.Equal((6, 17), CreditLimits.Of(facts));
        Assert.Equal((6, 14), CreditLimits.Of(facts with { Cgpa = 0.5m }));
    }

    [Fact]
    public void The_councils_exception_adds_three_hours_to_the_normal_limit_only()
    {
        var facts = Facts() with { Overrides = [Exception(RegistrationRuleCodes.CreditMax)] };

        Assert.Equal((14, 22), CreditLimits.Of(facts));

        // Art. 14-3 allows no more than 14 and names no exception.
        Assert.Equal((14, 14), CreditLimits.Of(facts with { Cgpa = 0.9m }));
    }

    [Fact]
    public void No_exception_lowers_the_minimum() => Assert.Equal([("CREDIT_MIN", null)],
        Refusals(Facts() with { Overrides = [Exception(RegistrationRuleCodes.CreditMin)] }, 201));

    /// <summary>Everything is passed, which is 126 hours, except the last courses of Level 4 and some choices.</summary>
    private static RegistrationFacts Graduating(int missingCourses, int missingChoices = 0) => Facts() with
    {
        AcademicLevel = 4,
        PassedCourseIds =
            Courses(101, 10).Union(Courses(201, 10)).Union(Courses(301, 10)).Union(Courses(401, 10 - missingCourses))
                .Union(Courses(901, 3 - missingChoices)).ToHashSet(),
    };

    [Fact]
    public void A_student_who_needs_less_than_the_minimum_to_graduate_has_no_minimum()
    {
        Assert.Equal((0, 19), CreditLimits.Of(Graduating(missingCourses: 4)));
        Assert.Empty(Refusals(Graduating(missingCourses: 4), 410));
    }

    [Fact]
    public void A_student_who_needs_the_minimum_or_more_keeps_it()
    {
        var needsFourteen = Graduating(missingCourses: 4, missingChoices: 1);

        Assert.Equal((14, 19), CreditLimits.Of(needsFourteen));
        Assert.Equal([("CREDIT_MIN", null)], Refusals(needsFourteen, 410));
    }

    [Fact]
    public void An_awaited_result_counts_as_passed_so_the_limit_reveals_nothing()
    {
        var awaited = new HashSet<int> { 406 };
        var passed = Graduating(missingCourses: 4) with { AwaitedCourseIds = awaited };
        var failed = Graduating(missingCourses: 5) with { AwaitedCourseIds = awaited };

        Assert.Equal((0, 19), CreditLimits.Of(passed));
        Assert.Equal(CreditLimits.Of(passed), CreditLimits.Of(failed));
    }

    [Fact]
    public void The_last_term_lifts_the_minimum_of_a_period_and_not_the_limit_of_a_low_average()
    {
        var facts = Graduating(missingCourses: 1) with
        {
            Period = new(PeriodType.Late, true, MinCredits: 6),
            Cgpa = 0.9m,
        };

        Assert.Equal((0, 14), CreditLimits.Of(facts));
    }

    [Fact]
    public void The_summer_has_six_hours_at_most_and_no_minimum()
    {
        Assert.Equal((0, 6), CreditLimits.Of(Facts(Term.Summer) with { Cgpa = 0.5m }));
        Assert.Empty(Refusals(Facts(Term.Summer), 901));
        Assert.Empty(Refusals(Facts(Term.Summer), 201, 202));
        Assert.Equal([("SUMMER_ELIGIBLE", null)], Refusals(Facts(Term.Summer), 201, 202, 901));
    }

    [Fact]
    public void Courses_that_are_already_registered_count()
    {
        var facts = Facts() with { RegisteredCredits = FifteenHours.ToDictionary(c => c, _ => (byte)3) };

        Assert.Equal(18, RegistrationRules.Check(facts, [206]).TotalCredits);
        Assert.Empty(Refusals(facts, 206));
        Assert.Equal([("CREDIT_MAX", null)], Refusals(facts, 206, 901));
    }

    [Fact]
    public void A_period_may_limit_the_number_of_courses() => Assert.Equal([("MAX_COURSES_PER_TERM", null)],
        Refusals(Facts() with { Period = new(PeriodType.Regular, true, MaxCourses: 4) }, FifteenHours));
}

[Trait("Task", "T08.3")]
public sealed class WholeRequestTests : RegistrationRulesTest
{
    [Fact]
    public void Every_problem_is_shown_at_once_in_the_order_of_the_rules()
    {
        var facts = With(Facts() with { HasAdvisor = false, Period = new(PeriodType.Regular, false) },
            201, c => c with { Offer = null });

        Assert.Equal(
            [("NO_ADVISOR", null), ("PERIOD_OPEN", null), ("OFFERED", 201), ("LEVEL", 301), ("CREDIT_MIN", null)],
            Refusals(facts, 201, 301));
    }

    [Fact]
    public void A_rule_that_finds_nothing_says_pass_once()
    {
        var check = RegistrationRules.Check(Facts(), FifteenHours);

        Assert.True(check.CanConfirm);
        Assert.All(check.Findings, f => Assert.Equal((ValidationSeverity.Pass, null), (f.Severity, f.CourseId)));
        Assert.Equal(check.Findings.Count, check.Findings.Select(f => f.RuleCode).Distinct().Count());
        Assert.Contains(check.Findings, f => f.RuleCode == "PREREQ");
    }

    [Fact]
    public void A_course_and_its_prerequisite_need_the_councils_exception()
    {
        var facts = With(Facts(), 205, c => c with { Prerequisites = [[204]] });

        Assert.Equal([("PREREQ_SAME_TERM", 205)], Refusals(facts, FifteenHours));
        Assert.Equal([("PREREQ", 205)], Refusals(facts, 201, 202, 203, 205, 206));
        Assert.Empty(Refusals(
            facts with { Overrides = [Exception(RegistrationRuleCodes.PrereqSameTerm)] }, FifteenHours));
    }

    [Fact]
    public void An_alternative_that_is_passed_needs_no_exception_beside_the_other_one()
    {
        var facts = With(Facts(), 205, c => c with { Prerequisites = [[204, 101]] });

        Assert.Empty(Refusals(facts, FifteenHours));
        Assert.Equal([("PREREQ_SAME_TERM", 205)],
            Refusals(facts with { PassedCourseIds = new HashSet<int>() }, FifteenHours));
    }

    [Fact]
    public void Only_an_exception_that_was_needed_is_reported_as_used()
    {
        var (extraHours, sameTerm) = (Exception(RegistrationRuleCodes.CreditMax),
            Exception(RegistrationRuleCodes.PrereqSameTerm));
        var facts = With(Facts(), 205, c => c with { Prerequisites = [[204]] }) with
        {
            Overrides = [extraHours, sameTerm],
        };

        var normal = RegistrationRules.Check(facts, FifteenHours);
        var large = RegistrationRules.Check(facts, [201, 202, 203, 204, 206, 207, 901, 902]);

        Assert.Same(sameTerm, normal.OverrideFor(205));
        Assert.Null(normal.OverrideFor(201));
        Assert.Same(extraHours, large.OverrideFor(201));
    }

    [Fact]
    public void Choosing_too_many_courses_of_one_group_is_refused() => Assert.Equal(
        [("ELECTIVE_GROUP", 901), ("ELECTIVE_GROUP", 902), ("ELECTIVE_GROUP", 903)],
        Refusals(Facts(), 201, 202, 203, 901, 902, 903));

    [Fact]
    public void A_course_outside_the_recommendations_is_only_a_warning()
    {
        var facts = Facts() with { SuggestedCourseIds = Courses(201, 4) };

        var check = RegistrationRules.Check(facts, FifteenHours);

        var warning = Assert.Single(check.Findings, f => f.Severity == ValidationSeverity.Warning);
        Assert.Equal(("NOT_RECOMMENDED", 205), (warning.RuleCode, warning.CourseId));
        Assert.True(check.CanConfirm);
    }

    [Fact]
    public void In_the_add_drop_week_the_request_is_the_whole_list()
    {
        var facts = Facts(period: PeriodType.AddDrop) with
        {
            RegisteredCredits = FifteenHours.ToDictionary(c => c, _ => (byte)3),
        };

        // A course the student keeps has its seat, so a full offering does not matter.
        facts = With(facts, 201, c => c with { Offer = new(1, 0, false) });
        var check = RegistrationRules.Check(facts, [201, 202, 203, 204, 206]);

        Assert.True(check.CanConfirm);
        Assert.Equal((15, [206], [205]), (check.TotalCredits, check.AddedCourseIds.ToArray(), check.DroppedCourseIds.ToArray()),
            (a, b) => a.Item1 == b.Item1 && a.Item2.SequenceEqual(b.Item2) && a.Item3.SequenceEqual(b.Item3));
        Assert.Equal([("CREDIT_MIN", null)], Refusals(facts, 201, 202, 203, 204));
    }

    [Fact]
    public void A_course_kept_with_the_exception_cannot_lose_its_prerequisite()
    {
        var facts = With(Facts(period: PeriodType.AddDrop), 205, c => c with { Prerequisites = [[204]] }) with
        {
            RegisteredCredits = FifteenHours.ToDictionary(c => c, _ => (byte)3),
            Overrides = [Exception(RegistrationRuleCodes.PrereqSameTerm)],
        };

        Assert.Equal([("PREREQ", 205)], Refusals(facts, 201, 202, 203, 205, 206));
    }

    [Fact]
    public void An_empty_request_is_not_confirmed() => Assert.False(RegistrationRules.Check(Facts(), []).CanConfirm);
}
