using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The contact data that a student changes alone (decided on 2026-12-24).</summary>
[Trait("Task", "T07.6")]
[Trait("Gate", "T07")]
public sealed class StudentContactTests(SqlServerFixture sql) : RecordTest(sql)
{
    private Task<HttpResponseMessage> SaveAsync(string token, object contact) =>
        SendAsync(HttpMethod.Put, "students/me/contact", token, contact);

    private async Task<(Student Student, string Token)> StudentWithContactAsync()
    {
        var student = await StudentAsync();
        await ChangeUserAsync(student.UserId, u => u.UpdateContact("01000000000", "other@example.com", "photo.png"));
        return (student, await TokenOfAsync(student));
    }

    [Fact]
    public async Task The_student_changes_the_phone_and_the_alternate_email_and_nothing_else()
    {
        var (student, token) = await StudentWithContactAsync();

        var saved = await SaveAsync(token, new
        {
            phoneNumber = "+201111111111",
            alternateEmail = " New@Example.com ",
            email = "new@example.com",
            fullNameAr = "اسم آخر",
            academicLevel = 4,
        });

        Assert.Equal(200, (int)saved.StatusCode);
        Assert.Equal("""{"phoneNumber":"+201111111111","alternateEmail":"new@example.com"}""",
            await saved.Content.ReadAsStringAsync(Token));
        var profile = await GetAsync("students/me/profile", token);
        Assert.Equal(("+201111111111", "new@example.com", student.User.Email, student.User.FullNameAr, 1), (
            profile.Text("phoneNumber"), profile.Text("alternateEmail"), profile.Text("email"),
            profile.Text("fullNameAr"), profile.Int("academicLevel")));
        Assert.Equal("photo.png", await DbAsync(db => db.Users.Where(u => u.UserId == student.UserId)
            .Select(u => u.PhotoRef).SingleAsync(Token)));
    }

    [Fact]
    public async Task An_empty_or_missing_field_removes_the_contact()
    {
        var (_, token) = await StudentWithContactAsync();

        await SaveAsync(token, new { phoneNumber = "" });

        var profile = await GetAsync("students/me/profile", token);
        Assert.True(profile.IsNull("phoneNumber") && profile.IsNull("alternateEmail"));
    }

    [Theory]
    [InlineData("call me", null)]
    [InlineData("012345678901234567890", null)]
    [InlineData(null, "not an email")]
    public async Task Contact_data_that_cannot_work_is_refused_and_nothing_changes(string? phone, string? email)
    {
        var (_, token) = await StudentWithContactAsync();

        await RefusedAsync(SaveAsync(token, new { phoneNumber = phone, alternateEmail = email }), 400, "INVALID_REQUEST");

        var profile = await GetAsync("students/me/profile", token);
        Assert.Equal(("01000000000", "other@example.com"),
            (profile.Text("phoneNumber"), profile.Text("alternateEmail")));
    }

    [Fact]
    public async Task Only_the_student_can_change_it()
    {
        var (student, token) = await StudentWithContactAsync();
        var advisor = await AdvisorTokenOfAsync(student);

        Assert.Equal(403, (int)(await SaveAsync(advisor, new { })).StatusCode);
        Assert.False((await SendAsync(
            HttpMethod.Put, $"students/{student.StudentId}/contact", advisor, new { })).IsSuccessStatusCode);
        Assert.Equal("01000000000", (await GetAsync("students/me/profile", token)).Text("phoneNumber"));
    }
}
