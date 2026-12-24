using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T03.03")]
public class CalendarTests
{
    private static Semester NewSemester() => new("2026/2027", Term.First, Today, Today.AddDays(105));

    private static RegistrationPeriod NewPeriod() => new(1, PeriodType.Regular, Now, Now.AddDays(7));

    [Theory]
    [InlineData("2026")]
    [InlineData("2026/2028")]
    [InlineData("2027/2026")]
    public void An_academic_year_is_two_consecutive_years(string year) =>
        AssertRefused("INVALID_VALUE", () => new Semester(year, Term.First, Today, Today.AddDays(1)));

    [Fact]
    public void A_semester_moves_forward_only_and_closing_locks_results()
    {
        var semester = NewSemester();
        AssertRefused("INVALID_STATE", semester.Close);

        semester.Start();
        Assert.False(semester.ResultsLocked);
        semester.Close();

        Assert.True(semester.ResultsLocked);
        AssertRefused("INVALID_STATE", semester.Start);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 1)]
    [InlineData(6, 1)]
    [InlineData(7, 2)]
    public void Weeks_are_counted_from_the_first_day(int days, int week) =>
        Assert.Equal(week, NewSemester().WeekOf(Today.AddDays(days)));

    [Fact]
    public void The_usual_registration_runs_from_the_week_before_the_semester_to_a_month_after_its_start()
    {
        var semester = new Semester("2026/2027", Term.First, new(2026, 9, 19), new(2027, 1, 14));

        var (opensAt, closesAt) = RegistrationPeriod.UsualWindow(semester.StartDate);

        Assert.Equal(new DateTime(2026, 9, 12, 0, 0, 0, DateTimeKind.Utc), opensAt);
        Assert.Equal(new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc), closesAt);
    }

    [Fact]
    public void Registration_is_open_only_inside_its_window_after_it_was_opened()
    {
        var period = NewPeriod();
        Assert.False(period.IsOpenAt(Now));

        period.Open(null);

        Assert.False(period.IsOpenAt(Now.AddTicks(-1)));
        Assert.True(period.IsOpenAt(Now));
        Assert.False(period.IsOpenAt(Now.AddDays(7)));
        period.Close(null);
        Assert.False(period.IsOpenAt(Now));
        AssertRefused("INVALID_STATE", () => period.Open(null));
    }

    [Fact]
    public void A_period_with_reversed_limits_is_refused()
    {
        AssertRefused("INVALID_VALUE", () => new RegistrationPeriod(1, PeriodType.Regular, Now, Now));
        AssertRefused("INVALID_VALUE",
            () => new RegistrationPeriod(1, PeriodType.Regular, Now, Now.AddDays(1), minCredits: 19, maxCredits: 14));
    }

    [Theory]
    [InlineData(null, 5000, true)]
    [InlineData(30, 29, true)]
    [InlineData(30, 30, false)]
    public void An_offering_takes_students_up_to_its_capacity(int? capacity, int registered, bool hasRoom) =>
        Assert.Equal(hasRoom, new CourseOffering(1, 1, capacity).HasRoomFor(registered));

    [Fact]
    public void Unpublishing_hides_the_result_again()
    {
        var publication = new GradePublication(1, ResultType.Final);
        publication.Publish(5, Now);
        Assert.True(publication.IsPublished);

        publication.Unpublish(6);

        Assert.False(publication.IsPublished);
        Assert.Null(publication.PublishedAt);
    }
}

[Trait("Task", "T03.04")]
public class CatalogTests
{
    [Theory]
    [InlineData(CourseScope.University, 1)]
    [InlineData(CourseScope.College, null)]
    [InlineData(CourseScope.Department, null)]
    public void Only_university_courses_have_no_department(CourseScope scope, int? departmentId) =>
        AssertRefused("INVALID_VALUE", () => new Course("C1", "مقرر", 2, scope, 1, departmentId));

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void A_course_belongs_to_levels_1_to_4(byte level) =>
        AssertRefused("INVALID_VALUE", () => new Course("C1", "مقرر", 2, CourseScope.Department, level, 1));

    [Fact]
    public void A_zero_credit_course_is_allowed_for_the_training() =>
        Assert.Equal(0, new Course("TR", "تدريب", 0, CourseScope.Department, 3, 1).CreditHours);

    [Fact]
    [Trait("Task", "T04.7")]
    public void Two_courses_can_share_an_official_code()
    {
        var second = new Course("ج 221", "أساسيات علم جيولوجيا البيئة", 3, CourseScope.Department, 2, 1, codeVariant: "ب");

        Assert.Equal(("ج 221", "ب", "ج 221@ب"), (second.CourseCode, second.CodeVariant, second.CourseKey));
        Assert.Equal("ج 221", new Course("ج 221", "مقرر", 3, CourseScope.Department, 2, 1).CourseKey);
        AssertRefused("INVALID_VALUE", () => new Course("ج 221@ب", "مقرر", 3, CourseScope.Department, 2, 1));
    }

    [Fact]
    public void A_course_cannot_require_itself() =>
        AssertRefused("SELF_PREREQUISITE", () => new CoursePrerequisite(7, 7, 1));

    [Fact]
    public void A_prerequisite_ends_once()
    {
        var prerequisite = new CoursePrerequisite(7, 6, 1);
        prerequisite.End(3);

        Assert.False(prerequisite.IsActive);
        AssertRefused("INVALID_STATE", () => prerequisite.End(4));
    }
}

[Trait("Task", "T03.05")]
public class StudyPlanTests
{
    private static StudyPlan NewPlan() => StudyPlan.ForProgram(1, "خطة", 1, 1, 146);

    [Fact]
    public void A_plan_belongs_to_a_program_or_to_a_division()
    {
        var level1 = StudyPlan.ForDivision(2, "المستوى الأول", 1, 1, 38);

        Assert.Equal((1, null), (NewPlan().ProgramId, NewPlan().DivisionId));
        Assert.Equal((null, 2), (level1.ProgramId, level1.DivisionId));
    }

    [Fact]
    public void A_course_is_in_the_plan_once()
    {
        var plan = NewPlan();
        plan.AddRequiredCourse(10, 1, 3, 2, 1);

        AssertRefused("DUPLICATE_COURSE", () => plan.AddRequiredCourse(10, 2, 3, 2, 1));
    }

    [Fact]
    public void An_elective_needs_a_group_of_the_same_plan()
    {
        var plan = NewPlan();
        var group = plan.AddElectiveGroup("اختياري", 6);
        plan.AddElectiveCourse(10, 1, group, 3, 2, 1);

        Assert.False(Assert.Single(plan.Courses).IsRequired);
        AssertRefused("INVALID_VALUE", () => NewPlan().AddElectiveCourse(10, 1, group, 3, 2, 1));
    }

    [Fact]
    [Trait("Task", "T04.7")]
    public void A_plan_course_has_its_own_hours_and_prerequisites()
    {
        var plan = NewPlan();
        plan.AddRequiredCourse(10, 1, 2, 2, 1);
        plan.AddPrerequisite(10, [7]);
        plan.AddPrerequisite(10, [8, 9]);
        plan.NoteUnknownPrerequisites(10, "ج 223");

        var course = Assert.Single(plan.Courses);
        Assert.Equal((2, "ج 223"), (course.CreditHours, course.UnknownPrerequisites));
        Assert.Equal([(1, 7), (2, 8), (2, 9)],
            course.Prerequisites.Select(p => ((int)p.GroupNo, p.PrerequisiteCourseId)));
    }

    [Theory]
    [Trait("Task", "T04.7")]
    [InlineData(true, 7, 8)]
    [InlineData(true, 7, 9)]
    [InlineData(false, 7)]
    [InlineData(false, 8, 9)]
    public void Every_prerequisite_is_needed_but_one_alternative_is_enough(bool expected, params int[] passed)
    {
        var plan = NewPlan();
        plan.AddRequiredCourse(10, 1, 3, 2, 1);
        plan.AddPrerequisite(10, [7]);
        plan.AddPrerequisite(10, [8, 9]);

        Assert.Equal(expected, plan.Courses.Single().HasPrerequisitesIn(passed.ToHashSet()));
    }

    [Fact]
    [Trait("Task", "T04.7")]
    public void A_course_without_prerequisites_is_open()
    {
        var plan = NewPlan();
        plan.AddRequiredCourse(10, 1, 3, 2, 1);

        Assert.True(plan.Courses.Single().HasPrerequisitesIn(new HashSet<int>()));
    }

    [Fact]
    [Trait("Task", "T04.7")]
    public void Wrong_prerequisites_are_refused()
    {
        var plan = NewPlan();
        plan.AddRequiredCourse(10, 1, 3, 2, 1);

        AssertRefused("SELF_PREREQUISITE", () => plan.AddPrerequisite(10, [7, 10]));
        AssertRefused("INVALID_VALUE", () => plan.AddPrerequisite(10, []));
        AssertRefused("INVALID_VALUE", () => plan.AddPrerequisite(10, [7, 7]));
        AssertRefused("INVALID_VALUE", () => plan.AddPrerequisite(11, [7]));
        AssertRefused("INVALID_VALUE", () => plan.NoteUnknownPrerequisites(11, "ج 223"));
    }

    [Fact]
    public void A_category_has_one_requirement()
    {
        var plan = NewPlan();
        plan.SetRequirement(1, 8);

        AssertRefused("DUPLICATE_CATEGORY", () => plan.SetRequirement(1, 30));
    }

    [Fact]
    public void An_active_plan_cannot_be_edited()
    {
        var plan = NewPlan();
        plan.Activate();

        AssertRefused("INVALID_STATE", () => plan.AddRequiredCourse(10, 1, 3, 2, 1));
        AssertRefused("INVALID_STATE", () => plan.AddPrerequisite(10, [7]));
        AssertRefused("INVALID_STATE", () => plan.NoteUnknownPrerequisites(10, "ج 223"));
        AssertRefused("INVALID_STATE", () => plan.AddElectiveGroup("اختياري", 6));
        AssertRefused("INVALID_STATE", () => plan.SetRequirement(1, 8));
    }

    [Fact]
    public void A_plan_goes_from_draft_to_active_to_retired()
    {
        var plan = NewPlan();
        AssertRefused("INVALID_STATE", () => plan.Retire(5));
        plan.Activate();
        plan.Retire(5);

        Assert.Equal(StudyPlanStatus.Retired, plan.Status);
        AssertRefused("INVALID_STATE", plan.Activate);
    }
}
