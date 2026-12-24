using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Domain.UnitTests;

/// <summary>Courses 1 to 5 of each level belong to the first term, and 6 to 10 to the second one.</summary>
[Trait("Task", "T09.1")]
public sealed class RecommendationPlannerTests : RegistrationRulesTest
{
    private static readonly HashSet<int> None = [];

    private static readonly Dictionary<int, byte> Terms = (
        from level in Enumerable.Range(1, 4)
        from number in Enumerable.Range(1, 10)
        select (Id: (level * 100) + number, Term: (byte)(number <= 5 ? 1 : 2))).ToDictionary(c => c.Id, c => c.Term);

    private static IReadOnlyList<PlannedCourse> Plan(RegistrationFacts facts, HashSet<int>? awaited = null) =>
        RecommendationPlanner.Plan(facts, Terms, awaited ?? None);

    private static int[] Ids(IEnumerable<PlannedCourse> plan) => [.. plan.Select(c => c.CourseId)];

    private static RegistrationFacts Requires(RegistrationFacts facts, int course, params int[] prerequisites) =>
        RequiresOneOf(facts, course, [.. prerequisites.Select(p => (int[])[p])]);

    /// <summary>One passed course of every group is enough.</summary>
    private static RegistrationFacts RequiresOneOf(RegistrationFacts facts, int course, params int[][] groups) =>
        With(facts, course, c => c with { Prerequisites = groups });

    [Fact]
    public void The_required_courses_of_the_term_come_first_and_choices_fill_the_rest()
    {
        var plan = Plan(Facts());

        Assert.Equal([201, 202, 203, 204, 205, 901, 902], Ids(plan));
        Assert.All(plan.Take(5), c =>
            Assert.Equal((RecommendationKind.Mandatory, "PLAN_NEXT"), (c.Kind, c.ReasonCode)));
        Assert.All(plan.Skip(5), c =>
            Assert.Equal((RecommendationKind.Elective, "ELECTIVE"), (c.Kind, c.ReasonCode)));
        Assert.All(plan, c => Assert.NotEmpty(c.ReasonText));
    }

    [Fact]
    public void A_failed_course_comes_before_everything()
    {
        var facts = Requires(Facts() with { FailedCourseIds = new HashSet<int> { 206 } }, 301, 201);

        var plan = Plan(facts);

        Assert.Equal([206, 201, 202], Ids(plan).Take(3));
        Assert.Equal((RecommendationKind.Retake, "FAILED_RETAKE"), (plan[0].Kind, plan[0].ReasonCode));
    }

    [Fact]
    public void A_failure_that_was_passed_later_is_not_repeated() => Assert.DoesNotContain(101,
        Ids(Plan(Facts() with { FailedCourseIds = new HashSet<int> { 101 } })));

    [Fact]
    public void The_course_that_opens_more_comes_earlier_and_names_what_it_opens()
    {
        // 205 opens 301, which opens 401. 203 opens one course only.
        var facts = Requires(Requires(Requires(Facts(), 301, 205), 401, 301), 302, 203);

        var plan = Plan(facts);

        Assert.Equal([205, 203, 201], Ids(plan).Take(3));
        Assert.Equal((RecommendationKind.Prerequisite, "PREREQ_FIRST"), (plan[0].Kind, plan[0].ReasonCode));
        Assert.Contains("C301", plan[0].ReasonText);
        Assert.Contains("C401", plan[0].ReasonText);
    }

    [Fact]
    public void A_course_that_opens_only_a_choice_is_not_urgent() =>
        Assert.Equal(201, Ids(Plan(Requires(Facts(), 903, 205)))[0]);

    [Fact]
    public void A_choice_that_a_required_course_needs_is_urgent()
    {
        var plan = Plan(Requires(Facts(), 301, 903));

        Assert.Equal((903, RecommendationKind.Prerequisite), (plan[0].CourseId, plan[0].Kind));
    }

    [Fact]
    public void Of_several_ways_to_open_a_course_only_one_is_urgent()
    {
        // 903 is a choice and 204 has to be passed anyway, so 204 is the shorter way.
        var plan = Plan(RequiresOneOf(Facts(), 301, [903, 204, 205]));

        Assert.Equal([204, 201], Ids(plan).Take(2));
        Assert.Equal([204], Ids(plan.Where(c => c.Kind == RecommendationKind.Prerequisite)));
    }

    [Fact]
    public void Among_choices_the_one_that_can_be_taken_now_is_urgent()
    {
        var facts = With(RequiresOneOf(Facts(), 301, [901, 902]), 901, c => c with { Offer = null });

        Assert.Equal((902, RecommendationKind.Prerequisite), (Plan(facts)[0].CourseId, Plan(facts)[0].Kind));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_way_that_is_passed_or_awaited_leaves_nothing_urgent(bool passed)
    {
        var facts = RequiresOneOf(Facts(), 301, [901, 205]);

        var plan = passed
            ? Plan(facts with { PassedCourseIds = facts.PassedCourseIds.Append(901).ToHashSet() })
            : Plan(facts, awaited: [901]);

        Assert.Equal(201, plan[0].CourseId);
    }

    [Fact]
    public void An_unknown_prerequisite_is_a_warning_and_does_not_hide_the_course() => Assert.Contains(
        201, Ids(Plan(With(Facts(), 201, c => c with { UnknownPrerequisites = "X 1" }))));

    [Fact]
    public void A_long_list_of_opened_courses_fits_the_column()
    {
        var facts = Enumerable.Range(301, 10).Concat(Enumerable.Range(401, 10))
            .Aggregate(Facts(), (f, id) => With(f, id, c => c with { Code = new string('x', 20), Prerequisites = [[201]] }));

        Assert.InRange(Plan(facts)[0].ReasonText.Length, 1, 300);
    }

    [Fact]
    public void A_late_required_course_comes_before_those_of_the_term()
    {
        var passed = Courses(101, 10);
        passed.Remove(108);

        var plan = Plan(Facts() with { PassedCourseIds = passed });

        Assert.Equal((108, RecommendationKind.Mandatory, "GRAD_DELAY"),
            (plan[0].CourseId, plan[0].Kind, plan[0].ReasonCode));
    }

    [Fact]
    public void A_first_term_course_is_late_in_the_second_term()
    {
        var passed = Courses(101, 10);
        passed.UnionWith([201, 202, 203, 204]);

        var plan = Plan(Facts(Term.Second) with { PassedCourseIds = passed });

        Assert.Equal([205, 206, 207, 208, 209, 210], Ids(plan));
        Assert.Equal("GRAD_DELAY", plan[0].ReasonCode);
    }

    [Fact]
    public void The_hours_stay_within_the_students_own_limit()
    {
        var plan = Plan(Facts() with { Cgpa = 0.9m });

        // Fourteen hours: four courses of 3 and one of 2.
        Assert.Equal([201, 202, 203, 204, 901], Ids(plan));
    }

    [Fact]
    [Trait("Task", "T09.6")]
    public void A_choice_gives_way_to_a_longer_one_when_the_plan_is_too_short_to_confirm()
    {
        var facts = LowAverage(required: [201, 202, 203], choiceOfThreeHours: 910);

        // 201, 202, 203, 901 and 902 are 13 hours, and nothing fits in the last one.
        Assert.Equal([201, 202, 203, 901, 910], Ids(Plan(facts)));
        Assert.Empty(Refusals(facts, [201, 202, 203, 901, 910]));
    }

    [Fact]
    [Trait("Task", "T09.6")]
    public void A_required_course_never_gives_way_to_a_choice()
    {
        var facts = WithHours(LowAverage(required: [201, 202, 203, 204], choiceOfThreeHours: 910), 2, 204);
        Assert.Equal([201, 202, 203, 204, 910], Ids(Plan(facts)));

        // Required courses alone are 13 hours, so the plan stays too short and the student sees it.
        facts = WithHours(LowAverage(required: [201, 202, 203, 204, 205], choiceOfThreeHours: 910), 2, 204, 205);
        Assert.Equal([201, 202, 203, 204, 205], Ids(Plan(facts)));
    }

    [Fact]
    [Trait("Task", "T09.6")]
    public void A_choice_that_opens_a_required_course_stays()
    {
        var facts = Requires(LowAverage(required: [201, 202, 203], choiceOfThreeHours: 910), 301, 902);

        Assert.Equal([902, 201, 202, 203, 910], Ids(Plan(facts)));

        // Nothing else can leave now: 201 to 203 are required too.
        facts = Requires(facts, 302, 901);
        Assert.Equal([901, 902, 201, 202, 203], Ids(Plan(facts)));
    }

    [Fact]
    [Trait("Task", "T09.6")]
    public void A_required_course_may_give_way_to_a_longer_required_one()
    {
        var facts = WithHours(LowAverage(required: [201, 202, 203, 204, 205, 206]), 2, 201, 202) with
        {
            FailedCourseIds = new HashSet<int> { 201, 202, 206 },
        };

        // In the normal order 201, 202, 206, 203 and 204 are 13 hours. 205 replaces the last course of 2 hours.
        Assert.Equal([201, 206, 203, 204, 205], Ids(Plan(facts)));
    }

    [Fact]
    [Trait("Task", "T09.6")]
    public void A_plan_that_cannot_reach_the_minimum_stays_as_it_is() => Assert.Equal(
        [201, 202, 203, 901, 902], Ids(Plan(LowAverage(required: [201, 202, 203]))));

    /// <summary>A student limited to exactly 14 hours, who has only these required courses left in the term.</summary>
    private static RegistrationFacts LowAverage(int[] required, int? choiceOfThreeHours = null)
    {
        var facts = Facts() with { Cgpa = 0.9m };
        facts = facts with { PassedCourseIds = Passed(facts, required) };
        if (choiceOfThreeHours is not { } id)
        {
            return facts;
        }

        facts = facts with
        {
            Curriculum = facts.Curriculum with
            {
                Courses = [.. facts.Curriculum.Courses, new(id, null, 3, "UNIV", GroupId + 1)],
                Groups = [.. facts.Curriculum.Groups, new(GroupId + 1, 3, 1)],
            },
        };
        return With(facts, id, c => c with { Offer = new(id, null, false) });
    }

    private static HashSet<int> Passed(RegistrationFacts facts, params int[] except) =>
        [.. facts.PassedCourseIds, .. Courses(201, 10).Except(except)];

    private static RegistrationFacts WithHours(RegistrationFacts facts, byte hours, params int[] courses) =>
        courses.Aggregate(facts, (f, id) => With(f, id, c => c with { CreditHours = hours }));

    [Fact]
    public void The_limit_of_courses_in_the_period_applies() => Assert.Equal(4, Plan(
        Facts() with { Period = new(PeriodType.Regular, IsOpen: true, MaxCourses: 4) }).Count);

    [Fact]
    public void The_plan_needs_no_open_period_and_no_advisor() => Assert.Equal(7, Plan(
        Facts() with { Period = null, HasAdvisor = false }).Count);

    [Theory]
    [InlineData(PeriodType.Regular)]
    [InlineData(PeriodType.AddDrop)]
    public void Registering_the_plan_does_not_change_it(PeriodType period)
    {
        var before = Plan(Facts());
        var facts = With(Facts(period: period), 201, c => c with { Offer = new(1, 0, false) }) with
        {
            RegisteredCredits = new Dictionary<int, byte> { [201] = 3, [901] = 2 },
        };

        Assert.Equal(before, Plan(facts));
    }

    [Fact]
    public void A_course_whose_result_is_awaited_is_left_out_and_keeps_its_choice()
    {
        var plan = Plan(Requires(Facts(), 202, 201), awaited: [201, 901]);

        // 202 waits for the result of 201, and 901 leaves room for one more choice only.
        Assert.Equal([203, 204, 205, 902], Ids(plan));
    }

    [Fact]
    public void The_summer_offers_retakes_and_what_holds_the_student_back()
    {
        var passed = Courses(101, 10);
        passed.Remove(108);
        var facts = Requires(Facts(Term.Summer, PeriodType.Summer) with
        {
            PassedCourseIds = passed,
            FailedCourseIds = new HashSet<int> { 209 },
        }, 301, 201);

        var plan = Plan(facts);

        Assert.Equal([209, 201], Ids(plan));
        Assert.All(plan, c => Assert.Equal(RecommendationKind.Summer, c.Kind));
        Assert.Equal(["FAILED_RETAKE", "PREREQ_FIRST"], plan.Select(c => c.ReasonCode));
        Assert.Equal([209, 108], Ids(Plan(Requires(facts, 301))));
    }

    [Fact]
    public void The_summer_does_not_start_the_next_year() =>
        Assert.Empty(Plan(Facts(Term.Summer, PeriodType.Summer)));

    /// <summary>BR-REC-01 on many different students.</summary>
    [Theory]
    [Trait("Gate", "T09")]
    [InlineData(Term.First)]
    [InlineData(Term.Second)]
    [InlineData(Term.Summer)]
    public void Everything_in_the_plan_can_be_registered_together(Term term)
    {
        var random = new Random(9);
        var planned = 0;
        for (var student = 0; student < 300; student++)
        {
            var facts = RandomStudent(random, term);

            var ids = Ids(Plan(facts));

            planned += ids.Length;
            Assert.All(ids, id => Assert.DoesNotContain(
                RegistrationRules.CheckCourse(facts, id), f => f.Severity == ValidationSeverity.Fail));
            Assert.All(Refusals(facts, ids), f => Assert.Equal("CREDIT_MIN", f.Item1));
            Assert.Equal(ids.Length, ids.Distinct().Count());
        }

        Assert.True(planned > 300);
    }

    private static RegistrationFacts RandomStudent(Random random, Term term)
    {
        var facts = Facts(term);
        foreach (var id in facts.Courses.Keys.ToList())
        {
            facts = With(facts, id, c => c with
            {
                Offer = random.Next(5) == 0 ? null : new(id, random.Next(6) == 0 ? 0 : null, random.Next(8) == 0),
                Prerequisites = id < 900 && id > 200 && random.Next(3) == 0
                    ? [[.. Enumerable.Range(0, random.Next(1, 3)).Select(_ => ((id / 100 - 1) * 100) + random.Next(1, 11))]]
                    : [],
                UnknownPrerequisites = random.Next(10) == 0 ? "X 1" : null,
            });
        }

        var level = (byte)random.Next(1, 5);
        bool Reached(int id) => id > 900 || id / 100 <= level;
        return facts with
        {
            AcademicLevel = level,
            Cgpa = random.Next(4) == 0 ? 0.9m : 2.5m,
            PassedCourseIds = facts.Courses.Keys.Where(id => Reached(id) && random.Next(2) == 0).ToHashSet(),
            FailedCourseIds = facts.Courses.Keys.Where(id => Reached(id) && random.Next(4) == 0).ToHashSet(),
        };
    }

    private static HashSet<int> Courses(int first, int count) => AcademicCalculations.Courses(first, count);
}
