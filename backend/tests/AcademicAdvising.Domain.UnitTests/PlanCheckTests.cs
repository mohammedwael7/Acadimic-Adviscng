using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T04.2")]
public class PlanCheckTests
{
    private const int MaxLoad = 19;

    /// <summary>A program plan of 108 hours: 6 courses of 3 hours in each term of levels 2 to 4.</summary>
    private static List<PlannedCourse> Program() =>
    [
        .. from level in new byte[] { 2, 3, 4 }
           from term in new byte[] { 1, 2 }
           from number in Enumerable.Range(1, 6)
           select new PlannedCourse($"{level}{term}{number}", 3, "MAJOR", level, term, null),
    ];

    private static IReadOnlyList<string> Check(
        IReadOnlyList<PlannedCourse> courses, int expectedHours = 108, PlannedGroup[]? groups = null,
        Dictionary<string, int>? requirements = null, PlannedPrerequisite[]? prerequisites = null) =>
        PlanCheck.Problems(
            new PlanContent(
                courses, groups ?? [], requirements ?? new() { ["MAJOR"] = 108 }, expectedHours, prerequisites ?? []),
            expectedHours, MaxLoad);

    [Fact]
    public void A_complete_plan_has_no_problems() =>
        Assert.Empty(Check(Program(), prerequisites: [new("221", ["211"]), new("311", ["221"])]));

    [Fact]
    public void A_missing_course_is_found_by_the_hours() =>
        Assert.Contains("MAJOR: the courses give 105 hours, and the requirement is 108.", Check(Program()[1..]));

    [Fact]
    public void The_plan_total_is_the_number_of_the_regulations()
    {
        var problems = PlanCheck.Problems(
            new PlanContent(Program(), [], new Dictionary<string, int> { ["MAJOR"] = 108 }, 110, []), 108, MaxLoad);

        Assert.Equal(["The plan says 110 hours, and the regulations say 108."], problems);
    }

    [Fact]
    public void The_requirements_add_up_to_the_total() => Assert.Contains(
        "The requirements add up to 111 hours instead of 108.",
        Check(Program(), requirements: new() { ["MAJOR"] = 108, ["ELECT"] = 3 }));

    [Fact]
    public void A_choice_counts_its_required_hours_and_must_be_possible()
    {
        List<PlannedCourse> courses =
        [
            .. Program()[1..],
            new("E1", 3, "MAJOR", 2, 1, "اختياري"), new("E2", 3, "MAJOR", 2, 1, "اختياري"),
        ];

        Assert.Empty(Check(courses, groups: [new("اختياري", 3, 1)]));
        Assert.Contains("Group 'اختياري' needs 9 hours, and its courses give only 6.",
            Check(courses, groups: [new("اختياري", 9, 1)]));
        Assert.Contains("Group 'اختياري' needs 3 courses and has only 2.",
            Check(courses, groups: [new("اختياري", 3, 3)]));
    }

    [Fact]
    public void A_choice_stays_in_one_category_level_and_term()
    {
        List<PlannedCourse> courses =
        [
            .. Program()[1..],
            new("E1", 3, "MAJOR", 2, 1, "اختياري"), new("E2", 3, "MAJOR", 3, 1, "اختياري"),
        ];

        Assert.Contains("Group 'اختياري' mixes categories, levels or terms.",
            Check(courses, groups: [new("اختياري", 3, 1)]));
    }

    [Fact]
    public void Unknown_categories_and_groups_are_reported()
    {
        List<PlannedCourse> courses = [.. Program(), new("X", 3, "ELECT", 2, 1, "غير معرفة")];

        var problems = Check(courses);

        Assert.Contains("Course X is in category ELECT, which has no requirement.", problems);
        Assert.Contains("Course X is in group 'غير معرفة', which is not defined.", problems);
    }

    [Fact]
    public void A_term_cannot_be_heavier_than_the_allowed_load()
    {
        var courses = Program();
        courses[6] = courses[6] with { Term = 1 };

        Assert.Contains("Level 2, term 1 has 21 hours, and the limit is 19.", Check(courses));
    }

    [Fact]
    public void A_term_may_be_exactly_as_heavy_as_the_allowed_load()
    {
        var courses = Program();
        courses[0] = courses[0] with { CreditHours = 4 };
        courses[6] = courses[6] with { CreditHours = 2 };

        Assert.Empty(Check(courses));
    }

    [Fact]
    public void Only_university_courses_may_have_no_level()
    {
        var courses = Program();
        courses[0] = courses[0] with { Level = null, Term = null };

        Assert.Contains("Course 211 needs a level and a term.", Check(courses));
        Assert.Empty(PlanCheck.Problems(
            new PlanContent([new("ع1", 8, "UNIV", null, null, null)], [], new Dictionary<string, int> { ["UNIV"] = 8 }, 8, []),
            8, MaxLoad));
    }

    [Theory]
    [InlineData("211", "221")]
    [InlineData("211", "212")]
    public void A_prerequisite_comes_in_an_earlier_term(string course, string prerequisite) => Assert.Contains(
        $"Course {course} comes before or together with its prerequisite {prerequisite}.",
        Check(Program(), prerequisites: [new(course, [prerequisite])]));

    [Fact]
    [Trait("Task", "T04.7")]
    public void One_earlier_alternative_is_enough()
    {
        Assert.Empty(Check(Program(), prerequisites: [new("221", ["222", "211"])]));
        Assert.Empty(Check(Program(), prerequisites: [new("221", ["outside", "222"])]));
        Assert.Equal(["Course 221 comes before or together with its prerequisite 222|311."],
            Check(Program(), prerequisites: [new("221", ["222", "311"])]));
    }

    [Fact]
    [Trait("Task", "T04.7")]
    public void A_prerequisite_outside_the_plan_has_no_order() =>
        Assert.Empty(Check(Program(), prerequisites: [new("221", ["outside"])]));

    [Fact]
    public void A_course_is_in_the_plan_once() => Assert.Contains("Course 211 appears more than once.",
        Check([.. Program(), Program()[0]]));

    [Fact]
    public void A_circle_of_prerequisites_is_found()
    {
        Assert.Null(PrerequisiteCycle.Find([("C", "B"), ("B", "A"), ("C", "A")]));
        Assert.Equal(["A", "C", "B", "A"], PrerequisiteCycle.Find([("D", "A"), ("A", "C"), ("C", "B"), ("B", "A")]));
    }
}

[Trait("Task", "T04.1")]
public class ReloadTests
{
    [Fact]
    public void A_closed_semester_keeps_its_dates()
    {
        var semester = new Semester("2026/2027", Term.First, Today, Today.AddDays(100));
        semester.Reschedule(Today.AddDays(1), Today.AddDays(101));
        Assert.Equal((Today.AddDays(1), Today.AddDays(101)), (semester.StartDate, semester.EndDate));
        AssertRefused("INVALID_VALUE", () => semester.Reschedule(Today, Today));

        semester.Start();
        semester.Close();

        AssertRefused("INVALID_STATE", () => semester.Reschedule(Today, Today.AddDays(9)));
    }

    [Fact]
    public void A_registration_period_can_move_until_it_closes()
    {
        var period = new RegistrationPeriod(1, PeriodType.Regular, Now, Now.AddDays(7));
        period.Reschedule(Now, Now.AddDays(9));
        Assert.Equal(Now.AddDays(9), period.ScheduledCloseAt);
        AssertRefused("INVALID_VALUE", () => period.Reschedule(Now, Now));
        period.Open(null);
        period.Close(null);

        AssertRefused("INVALID_STATE", () => period.Reschedule(Now, Now.AddDays(9)));
    }

    [Fact]
    public void A_course_can_be_corrected()
    {
        var course = new Course("ر101", "قديم", 3, CourseScope.College, 1, 1);
        course.Correct("تفاضل وتكامل (1)", "Calculus (1)", 3, 2, 0, 1);

        Assert.Equal(("تفاضل وتكامل (1)", "Calculus (1)", 2, (byte?)1),
            (course.TitleAr, course.TitleEn, course.LectureHours, course.DefaultTermParity));
        AssertRefused("INVALID_VALUE", () => course.Correct("", null, 3, 2, 0, 1));
    }

    [Fact]
    public void An_offering_can_be_changed()
    {
        var offering = new CourseOffering(1, 1, 30);
        offering.Change(null, null, true, "د. أحمد");

        Assert.Equal((null, true, "د. أحمد"), (offering.Capacity, offering.SummerOnlyForRetake, offering.InstructorName));
        AssertRefused("INVALID_VALUE", () => offering.Change(0, null, false, null));
    }

    [Fact]
    public void A_name_can_be_corrected()
    {
        var user = NewStudentUser();
        user.CorrectName("اسم صحيح", null);

        Assert.Equal("اسم صحيح", user.FullNameAr);
        AssertRefused("INVALID_VALUE", () => user.CorrectName(" ", null));
    }
}
