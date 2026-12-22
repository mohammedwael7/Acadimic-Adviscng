using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T03.06")]
public class PeopleTests
{
    private static Student NewStudent(string nationalId = "30501011234567") =>
        new(NewStudentUser(), nationalId, "20260001", divisionId: 1, admissionSemesterId: 1);

    [Theory]
    [InlineData("3050101123456")]
    [InlineData("305010112345678")]
    [InlineData("3050101123456a")]
    [InlineData("٣٠٥٠١٠١١٢٣٤٥٦٧")]
    public void A_national_id_is_14_plain_digits(string nationalId) =>
        AssertRefused("INVALID_VALUE", () => NewStudent(nationalId));

    [Fact]
    public void Profiles_need_an_account_with_the_matching_role()
    {
        AssertRefused("INVALID_VALUE", () => new Student(NewStaff(), "30501011234567", "1", 1, 1));
        AssertRefused("INVALID_VALUE", () => new Advisor(NewStudentUser(), 1));
        AssertRefused("INVALID_VALUE", () => new Advisor(NewStaff(RoleName.Admin), 1));
    }

    [Fact]
    public void A_new_student_is_in_level_1_with_no_program()
    {
        var student = NewStudent();

        Assert.Equal((1, null, StudentStatus.Active), (student.AcademicLevel, student.ProgramId, student.Status));
    }

    [Fact]
    public void A_student_is_streamed_once()
    {
        var student = NewStudent();
        student.AssignProgram(3);

        AssertRefused("ALREADY_STREAMED", () => student.AssignProgram(4));
        Assert.Equal(3, student.ProgramId);
    }

    [Fact]
    public void Level_4_is_the_last_level()
    {
        var student = NewStudent();
        student.PromoteToNextLevel();
        student.PromoteToNextLevel();
        student.PromoteToNextLevel();

        Assert.Equal(4, student.AcademicLevel);
        AssertRefused("MAX_LEVEL", student.PromoteToNextLevel);
    }

    [Fact]
    public void A_graduate_can_no_longer_change()
    {
        var student = NewStudent();
        student.Graduate(Today);

        Assert.Equal(Today, student.GraduationDate);
        AssertRefused("INVALID_STATE", () => student.AssignProgram(3));
        AssertRefused("INVALID_STATE", student.PromoteToNextLevel);
        AssertRefused("INVALID_STATE", () => student.Graduate(Today));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void A_preference_is_between_1_and_10(byte order) =>
        AssertRefused("INVALID_VALUE", () => new StudentProgramChoice(1, 1, order, 1));

    [Fact]
    public void A_preference_is_decided_once()
    {
        var choice = new StudentProgramChoice(1, 1, 10, 1);
        choice.Decide(assigned: false, Now);

        Assert.Equal(ChoiceOutcome.NotAssigned, choice.Outcome);
        AssertRefused("INVALID_STATE", () => choice.Decide(assigned: true, Now));
    }

    [Fact]
    public void An_advisor_assignment_ends_once_and_not_before_it_began()
    {
        var assignment = new AdvisorAssignment(1, 1, Today, 1);
        AssertRefused("INVALID_VALUE", () => assignment.End(Today.AddDays(-1)));

        assignment.End(Today);

        Assert.False(assignment.IsCurrent);
        AssertRefused("INVALID_STATE", () => assignment.End(Today));
    }

    [Fact]
    public void A_plan_assignment_ends_once_and_not_before_it_began()
    {
        var assignment = new StudentStudyPlan(1, 1, Today);
        AssertRefused("INVALID_VALUE", () => assignment.End(Today.AddDays(-1)));

        assignment.End(Today);

        AssertRefused("INVALID_STATE", () => assignment.End(Today));
    }
}
