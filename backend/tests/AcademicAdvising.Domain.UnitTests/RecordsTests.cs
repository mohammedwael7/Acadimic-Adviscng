using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T03.09")]
public class RecordsTests
{
    private static readonly GradeScale A = Grade("أ", 3.5m, 5.0m);
    private static readonly GradeScale Deprived = Grade(GradeScale.Deprived);

    private static Enrollment NewEnrollment() => Enrollment.Register(1, new CourseOffering(10, 2), 3, 1, 1);

    private static SemesterFigures Figures(
        decimal? gpa = 2m, short attempted = 15, short earned = 12, byte level = 1) =>
        new(gpa, gpa, attempted, earned, attempted, earned, level, StandingCode.Good);

    [Fact]
    public void An_enrollment_takes_its_course_and_semester_from_the_offering()
    {
        var enrollment = NewEnrollment();

        Assert.Equal((10, 2), (enrollment.CourseId, enrollment.SemesterId));
    }

    [Fact]
    public void An_override_registration_names_the_override() => AssertRefused("INVALID_VALUE",
        () => Enrollment.Register(1, new CourseOffering(10, 2), 3, 1, 1, EnrollmentMode.Override));

    [Fact]
    public void An_exemption_does_not_go_through_an_offering() => AssertRefused("INVALID_VALUE",
        () => Enrollment.Register(1, new CourseOffering(10, 2), 3, 1, 1, EnrollmentMode.Exempted));

    [Theory]
    [InlineData(3.4)]
    [InlineData(5.1)]
    public void Points_stay_inside_the_band_of_the_grade(double points) => AssertRefused("INVALID_VALUE",
        () => NewEnrollment().Complete(A, (decimal)points, 90, 50, null, Now));

    [Theory]
    [InlineData(3.5)]
    [InlineData(5.0)]
    public void Both_ends_of_the_band_are_accepted(double points)
    {
        var enrollment = NewEnrollment();
        enrollment.Complete(A, (decimal)points, 90, 50, null, Now);

        Assert.Equal((EnrollmentStatus.Completed, "أ"), (enrollment.Status, enrollment.GradeLetter));
    }

    [Fact]
    public void A_score_is_a_percentage() =>
        AssertRefused("INVALID_VALUE", () => NewEnrollment().Complete(A, 4m, 101, null, null, Now));

    [Fact]
    public void A_result_is_recorded_once()
    {
        var enrollment = NewEnrollment();
        enrollment.Complete(A, 4m, 90, 50, null, Now);

        AssertRefused("INVALID_STATE", () => enrollment.Complete(A, 5m, 100, 60, null, Now));
        AssertRefused("INVALID_STATE", enrollment.Drop);
    }

    [Fact]
    public void A_dropped_course_gets_no_result()
    {
        var enrollment = NewEnrollment();
        enrollment.Drop();

        AssertRefused("INVALID_STATE", () => enrollment.Complete(A, 4m, 90, 50, null, Now));
        AssertRefused("INVALID_STATE", () => enrollment.Deprive(Deprived, Now));
    }

    [Fact]
    public void Deprivation_and_the_deprived_grade_go_together()
    {
        AssertRefused("INVALID_VALUE", () => NewEnrollment().Complete(Deprived, 0, null, null, null, Now));
        AssertRefused("INVALID_VALUE", () => NewEnrollment().Deprive(A, Now));

        var enrollment = NewEnrollment();
        enrollment.Deprive(Deprived, Now);

        Assert.Equal((EnrollmentStatus.Deprived, 0m), (enrollment.Status, enrollment.GradePoints));
    }

    [Fact]
    public void Withdrawal_does_not_exist() => Assert.DoesNotContain(
        Enum.GetNames<EnrollmentStatus>(), n => n.Contains("Withdr", StringComparison.OrdinalIgnoreCase));

    [Fact]
    public void Impossible_semester_figures_are_refused()
    {
        AssertRefused("INVALID_VALUE", () => New(Figures(gpa: 5.01m)));
        AssertRefused("INVALID_VALUE", () => New(Figures(attempted: 12, earned: 15)));
        AssertRefused("INVALID_VALUE", () => New(Figures(level: 5)));
        Assert.Null(New(Figures(gpa: null)).CumulativeGpa);

        static StudentSemesterSummary New(SemesterFigures figures) => new(1, 1, figures, Now);
    }
}

[Trait("Task", "T08.4")]
public class RegisterAgainTests
{
    private static Enrollment Dropped()
    {
        var enrollment = Enrollment.Register(1, new CourseOffering(10, 2), 3, 2, 1);
        enrollment.Drop();
        return enrollment;
    }

    [Fact]
    public void A_dropped_course_comes_back_as_the_same_attempt()
    {
        var enrollment = Dropped();
        enrollment.RegisterAgain(4, 9, EnrollmentMode.Assisted, 70, null);

        Assert.Equal((EnrollmentStatus.Registered, (byte)2, (byte)4),
            (enrollment.Status, enrollment.AttemptNo, enrollment.CreditHoursAtEnrollment));
        Assert.Equal((9, EnrollmentMode.Assisted, 70),
            (enrollment.RegisteredByUserId, enrollment.RegistrationMode, enrollment.RegistrationRequestItemId));
    }

    [Fact]
    public void Only_a_dropped_course_comes_back() => AssertRefused("INVALID_STATE",
        () => Enrollment.Register(1, new CourseOffering(10, 2), 3, 1, 1)
            .RegisterAgain(3, 1, EnrollmentMode.Self, 70, null));

    [Fact]
    public void An_override_must_be_named() => AssertRefused("INVALID_VALUE",
        () => Dropped().RegisterAgain(3, 1, EnrollmentMode.Override, 70, null));
}
