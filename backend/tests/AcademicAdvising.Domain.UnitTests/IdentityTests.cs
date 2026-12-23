using AcademicAdvising.Domain.Identity;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T03.01")]
public class IdentityTests
{
    [Fact]
    public void A_student_logs_in_with_the_code_and_is_not_asked_to_change_it()
    {
        var user = NewStudentUser();

        Assert.True(user.HasRole(RoleName.Student));
        Assert.False(user.MustChangePassword);
        AssertRefused("STUDENT_CODE_IMMUTABLE", () => user.ChangePassword("new"));
        Assert.Equal("hash", user.PasswordHash);
    }

    [Fact]
    public void Staff_must_change_the_first_password()
    {
        var user = NewStaff();
        Assert.True(user.MustChangePassword);

        user.ChangePassword("new");

        Assert.Equal("new", user.PasswordHash);
        Assert.False(user.MustChangePassword);
    }

    [Fact]
    public void A_staff_account_cannot_be_created_as_a_student() =>
        AssertRefused("INVALID_VALUE", () => NewStaff(RoleName.Student));

    [Fact]
    public void Student_and_staff_roles_never_mix()
    {
        AssertRefused("INVALID_VALUE", () => NewStudentUser().AssignRole(RoleName.Admin, Now));
        AssertRefused("INVALID_VALUE", () => NewStaff().AssignRole(RoleName.Student, Now));
    }

    [Fact]
    public void Staff_can_hold_a_second_role_but_not_the_same_one_twice()
    {
        var user = NewStaff();
        user.AssignRole(RoleName.ProgramCoordinator, Now);

        Assert.True(user.HasRole(RoleName.ProgramCoordinator));
        AssertRefused("ROLE_ALREADY_ASSIGNED", () => user.AssignRole(RoleName.ProgramCoordinator, Now));
    }

    [Fact]
    public void The_account_locks_at_the_limit_and_opens_when_the_time_passes()
    {
        var user = NewStaff();
        user.RecordFailedLogin(Now, 3, TimeSpan.FromMinutes(15));
        user.RecordFailedLogin(Now, 3, TimeSpan.FromMinutes(15));
        Assert.False(user.IsLockedAt(Now));

        user.RecordFailedLogin(Now, 3, TimeSpan.FromMinutes(15));

        Assert.True(user.IsLockedAt(Now.AddMinutes(14)));
        Assert.False(user.IsLockedAt(Now.AddMinutes(15)));
    }

    [Fact]
    public void A_successful_login_resets_the_failures()
    {
        var user = NewStaff();
        user.RecordFailedLogin(Now, 2, TimeSpan.FromMinutes(15));
        user.RecordSuccessfulLogin(Now);
        user.RecordFailedLogin(Now, 2, TimeSpan.FromMinutes(15));

        Assert.False(user.IsLockedAt(Now));
        Assert.Equal(Now, user.LastLoginAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("Name <a@test.edu>")]
    public void An_invalid_email_is_refused(string email) =>
        AssertRefused("INVALID_VALUE", () => User.CreateStudent(email, "hash", "طالب", Now));

    [Fact]
    public void Emails_are_stored_in_one_form() =>
        Assert.Equal("a@test.edu", User.CreateStudent(" A@Test.edu ", "hash", "طالب", Now).Email);

    [Fact]
    public void Local_times_are_refused() =>
        AssertRefused("INVALID_VALUE", () => NewStaff().VerifyEmail(DateTime.SpecifyKind(Now, DateTimeKind.Local)));

    [Fact]
    public void A_refresh_token_stops_working_when_it_expires_or_is_revoked()
    {
        var token = new RefreshToken(1, "hash", Now, Now.AddDays(7));
        Assert.True(token.IsActiveAt(Now));
        Assert.False(token.IsActiveAt(Now.AddDays(7)));

        token.Revoke(Now.AddDays(1));
        token.Revoke(Now.AddDays(2));

        Assert.False(token.IsActiveAt(Now.AddDays(1)));
        Assert.Equal(Now.AddDays(1), token.RevokedAt);
    }

    [Fact]
    public void A_refresh_token_must_expire_in_the_future() =>
        AssertRefused("INVALID_VALUE", () => new RefreshToken(1, "hash", Now, Now));
}
