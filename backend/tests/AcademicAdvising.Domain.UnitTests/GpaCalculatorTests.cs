using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using static AcademicAdvising.Domain.UnitTests.AcademicCalculations;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T06.2")]
public class SemesterGpaTests
{
    [Fact]
    public void The_example_of_the_rules_document_gives_2_13()
    {
        var figures = GpaCalculator.Semester([Passed(1, 4.0), Passed(2, 3.0), Passed(3, 1.2, 2), Failed(4)]);

        Assert.Equal(new GpaFigures(2.13m, 11, 8), figures);
    }

    [Fact]
    public void An_exempted_course_is_outside_the_semester_figures() =>
        Assert.Equal(new GpaFigures(4m, 3, 3), GpaCalculator.Semester([Passed(1, 4.0), Exempted(2)]));

    [Fact]
    public void Without_counted_courses_there_is_no_gpa() =>
        Assert.Equal(new GpaFigures(null, 0, 0), GpaCalculator.Semester([Exempted(2), Passed(3, 5, credits: 0)]));

    [Fact]
    public void A_half_is_rounded_up() =>
        Assert.Equal(2.13m, GpaCalculator.Semester([Passed(1, 2.0, 7), Passed(2, 3.0, 1)]).Gpa);

    [Fact]
    public void Only_finished_enrollments_are_results()
    {
        var (dropped, deprived, exempted) = (Registered(), Registered(), Enrollment.Exempt(1, 11, 2, 3, 1));
        dropped.Drop();
        deprived.Deprive(Scale[6], Now);
        exempted.Complete(Scale[0], 4m, 90, null, null, Now);

        Assert.Null(CourseResult.From(Registered(), Scale));
        Assert.Null(CourseResult.From(dropped, Scale));
        Assert.Equal(Failed(10), CourseResult.From(deprived, Scale));
        Assert.Equal(Exempted(11) with { Points = 4m }, CourseResult.From(exempted, Scale));

        static Enrollment Registered() => Enrollment.Register(1, new CourseOffering(10, 2), 3, 1, 1);
    }
}

[Trait("Task", "T06.3")]
public class CumulativeGpaTests
{
    private static GpaFigures Cumulative(params CourseResult[] results) => GpaCalculator.Cumulative(results, Rules);

    [Fact]
    public void Two_failures_then_a_pass_count_as_one_failure_and_one_pass() =>
        Assert.Equal(new GpaFigures(1m, 6, 3), Cumulative(Failed(1), Failed(1), Passed(1, 2.0)));

    [Fact]
    public void Repeated_failures_without_a_pass_count_once() =>
        Assert.Equal(new GpaFigures(2m, 6, 3), Cumulative(Failed(1), Passed(2, 4.0), Failed(1), Failed(1)));

    [Fact]
    public void Failures_in_different_courses_all_count() =>
        Assert.Equal(new GpaFigures(1m, 9, 3), Cumulative(Failed(1), Failed(2), Passed(3, 3.0)));

    [Fact]
    public void An_exempted_course_adds_hours_and_does_not_touch_the_average() =>
        Assert.Equal(new GpaFigures(3m, 3, 6), Cumulative(Passed(1, 3.0), Exempted(2)));

    [Fact]
    public void The_average_weighs_the_hours() =>
        Assert.Equal(3.75m, Cumulative(Passed(1, 4.0, 3), Passed(2, 3.0, 1)).Gpa);

    [Fact]
    public void An_unknown_way_of_counting_is_refused_instead_of_guessed()
    {
        var rules = RulesWith(new AcademicRule(
            AcademicRuleCodes.CgpaFailCountMode, RuleValueType.String, "Other", false));

        AssertRefused("RULE_NOT_SUPPORTED", () => GpaCalculator.Cumulative([Failed(1)], rules));
    }
}
