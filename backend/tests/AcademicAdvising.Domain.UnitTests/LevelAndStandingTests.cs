using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Curriculum;
using static AcademicAdvising.Domain.UnitTests.AcademicCalculations;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T06.4")]
public class LevelTests
{
    private static byte Next(byte current, HashSet<int> passed, CurriculumMap? plan = null) =>
        LevelCalculator.AfterSemester(current, plan ?? Plan(), passed, Rules);

    [Theory]
    [InlineData(7, 1)]
    [InlineData(8, 2)]
    public void Level_2_needs_8_courses(int passed, byte level) => Assert.Equal(level, Next(1, Courses(101, passed)));

    [Fact]
    public void Level_2_also_accepts_24_hours_in_fewer_courses()
    {
        var plan = new CurriculumMap(
            [.. Courses(101, 6).Select(id => new CurriculumCourse(id, 1, 4, "COLL", null))], [],
            new Dictionary<string, int>());

        Assert.Equal(1, Next(1, Courses(101, 5), plan));
        Assert.Equal(2, Next(1, Courses(101, 6), plan));
    }

    [Fact]
    public void University_requirements_never_count()
    {
        var plan = Plan(extra: Courses(901, 4).Select(id => new CurriculumCourse(id, 1, 2, "UNIV", null)));

        Assert.Equal(1, Next(1, [.. Courses(101, 7), .. Courses(901, 4)], plan));
        Assert.Equal(3, Next(2, [.. Courses(101, 10), .. Courses(201, 10)], plan));
    }

    [Fact]
    public void Level_3_needs_all_of_level_1()
    {
        Assert.Equal(2, Next(2, [.. Courses(101, 9), .. Courses(201, 10)]));
        Assert.Equal(2, Next(2, [.. Courses(101, 10), .. Courses(201, 9)]));
        Assert.Equal(3, Next(2, [.. Courses(101, 10), .. Courses(201, 10)]));
    }

    [Fact]
    public void Level_4_needs_all_of_levels_1_and_2()
    {
        var level2WithEleven = Plan(extra: [new CurriculumCourse(211, 2, 3, "MAJOR", null)]);
        HashSet<int> passed = [.. Courses(101, 10), .. Courses(201, 10), .. Courses(301, 10)];

        Assert.Equal(3, Next(3, passed, level2WithEleven));
        Assert.Equal(4, Next(3, [.. passed, 211], level2WithEleven));
        Assert.Equal(3, Next(3, [.. passed.Where(id => id != 101)]));
    }

    [Fact]
    public void A_student_moves_one_level_at_a_time_and_stops_at_4()
    {
        HashSet<int> everything =
            [.. Courses(101, 10), .. Courses(201, 10), .. Courses(301, 10), .. Courses(401, 10)];

        Assert.Equal(2, Next(1, everything));
        Assert.Equal(4, Next(4, everything));
    }

    [Fact]
    public void A_choice_is_complete_when_its_hours_are_passed()
    {
        var plan = Plan(
            extra: Courses(151, 3).Select(id => new CurriculumCourse(id, 1, 3, "COLL", 7)),
            groups: [new CurriculumGroup(7, RequiredCredits: 6, RequiredCourses: 2)]);
        HashSet<int> passed = [.. Courses(101, 10), .. Courses(201, 10)];

        Assert.Equal(2, Next(2, [.. passed, 151], plan));
        Assert.Equal(3, Next(2, [.. passed, 151, 153], plan));
    }

    [Fact]
    public void Without_a_program_plan_the_student_stays_in_level_2() =>
        Assert.Equal(2, Next(2, Courses(101, 10), Plan(levels: 1)));
}

[Trait("Task", "T06.4")]
public class StandingTests
{
    [Theory]
    [InlineData(1.0, null, StandingCode.Good, false)]
    [InlineData(0.99, null, StandingCode.Warning, false)]
    [InlineData(0.99, StandingCode.Good, StandingCode.Warning, false)]
    [InlineData(0.99, StandingCode.Warning, StandingCode.Probation, false)]
    [InlineData(0.99, StandingCode.Probation, StandingCode.Probation, true)]
    [InlineData(1.0, StandingCode.Warning, StandingCode.Good, false)]
    [InlineData(1.0, StandingCode.Probation, StandingCode.Good, false)]
    public void Article_22_after_a_regular_semester(
        double cgpa, StandingCode? previous, StandingCode expected, bool dismissalRisk) => Assert.Equal(
        new StandingResult(expected, dismissalRisk),
        StandingCalculator.AfterSemester((decimal)cgpa, previous, Term.First, Rules));

    [Theory]
    [InlineData(0.5, null, StandingCode.Warning)]
    [InlineData(0.5, StandingCode.Warning, StandingCode.Warning)]
    [InlineData(0.5, StandingCode.Probation, StandingCode.Probation)]
    [InlineData(1.2, StandingCode.Probation, StandingCode.Good)]
    public void A_summer_semester_can_help_the_student_but_does_not_escalate(
        double cgpa, StandingCode? previous, StandingCode expected) => Assert.Equal(
        new StandingResult(expected, false),
        StandingCalculator.AfterSemester((decimal)cgpa, previous, Term.Summer, Rules));

    [Fact]
    public void Without_a_cgpa_there_is_nothing_to_warn_about() => Assert.Equal(
        new StandingResult(StandingCode.Good, false),
        StandingCalculator.AfterSemester(null, null, Term.First, Rules));
}

[Trait("Task", "T06.5")]
public class GraduationProgressTests
{
    private static readonly CurriculumMap WithUniversity = Plan(
        extra: Courses(901, 5).Select(id => new CurriculumCourse(id, null, 2, "UNIV", null)));

    [Fact]
    public void Progress_is_the_share_of_the_146_hours()
    {
        var progress = GraduationProgress.Of(
            WithUniversity, new HashSet<int>([.. Courses(101, 10), .. Courses(201, 4), .. Courses(901, 3)]), Rules);

        Assert.Equal((48, 146, 32.88m), (progress.EarnedCredits, progress.RequiredCredits, progress.Percentage));
    }

    [Fact]
    public void Extra_hours_in_one_category_do_not_fill_another()
    {
        var progress = GraduationProgress.Of(WithUniversity, Courses(901, 5), Rules);

        Assert.Equal(8, progress.EarnedCredits);
        Assert.Equal(new CategoryProgress("UNIV", Earned: 10, Required: 8),
            progress.Categories.Single(c => c.Category == "UNIV"));
    }

    [Fact]
    public void A_course_outside_the_plan_does_not_count() =>
        Assert.Equal(0m, GraduationProgress.Of(WithUniversity, Courses(777, 1), Rules).Percentage);

    [Fact]
    public void Before_streaming_the_whole_degree_is_still_the_target()
    {
        var division = new CurriculumMap(
            Plan(levels: 1).Courses, [], new Dictionary<string, int> { ["UNIV"] = 8, ["COLL"] = 30 });

        Assert.Equal(20.55m, GraduationProgress.Of(division, Courses(101, 10), Rules).Percentage);
    }
}
