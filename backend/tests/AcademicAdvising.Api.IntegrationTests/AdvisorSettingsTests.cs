using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The advisor's own data, notifications and password (FR-ADV-09).</summary>
[Trait("Task", "T18.4")]
[Trait("Gate", "T18")]
public sealed class AdvisorSettingsTests(SqlServerFixture sql) : AdvisorTest(sql)
{
    [Fact]
    public async Task The_advisor_reads_the_own_profile()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        await ChangeUserAsync(advisor.UserId, u => u.UpdateContact("01000000000", "other@example.com", null));
        await DbAsync(async db =>
        {
            (await db.Advisors.SingleAsync(a => a.AdvisorId == advisor.AdvisorId, Token))
                .UpdateOffice("الأحد 10-12", "مكتب 5");
            return await db.SaveChangesAsync(Token);
        });

        var profile = await GetAsync("advisor/profile", token);

        Assert.Equal((advisor.AdvisorId, "مرشد", advisor.User.Email, "01000000000"), (profile.Int("advisorId"),
            profile.Text("fullNameAr"), profile.Text("email"), profile.Text("phoneNumber")));
        Assert.Equal("other@example.com", profile.Text("alternateEmail"));
        Assert.Equal(("الأحد 10-12", "مكتب 5", "ر"), (profile.Text("officeHours"), profile.Text("officeLocation"),
            profile.GetProperty("department").Text("code")));
    }

    [Fact]
    public async Task The_advisor_changes_the_phone_and_the_alternate_email_and_nothing_else()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        await ChangeUserAsync(advisor.UserId, u => u.UpdateContact(null, null, "photo.png"));

        var saved = await SaveAsync(token, new
        {
            phoneNumber = "+201000000000", alternateEmail = " Other@Example.com ", email = "new@example.com",
            fullNameAr = "اسم آخر", officeLocation = "مكتب 9",
        });

        Assert.Equal(200, (int)saved.StatusCode);
        var profile = await GetAsync("advisor/profile", token);
        Assert.Equal(("+201000000000", "other@example.com", advisor.User.Email, "مرشد"), (profile.Text("phoneNumber"),
            profile.Text("alternateEmail"), profile.Text("email"), profile.Text("fullNameAr")));
        Assert.True(profile.IsNull("officeLocation"));
        Assert.Equal(profile.GetRawText(), await saved.Content.ReadAsStringAsync(Token));
        Assert.Equal("photo.png", await DbAsync(db => db.Users.Where(u => u.UserId == advisor.UserId)
            .Select(u => u.PhotoRef).SingleAsync(Token)));
    }

    [Fact]
    public async Task An_empty_field_removes_the_contact()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        await ChangeUserAsync(advisor.UserId, u => u.UpdateContact("01000000000", "other@example.com", null));

        await SaveAsync(token, new { phoneNumber = "", alternateEmail = "" });

        var profile = await GetAsync("advisor/profile", token);
        Assert.True(profile.IsNull("phoneNumber") && profile.IsNull("alternateEmail"));
    }

    [Theory]
    [InlineData("call me", null)]
    [InlineData("012345678901234567890", null)]
    [InlineData(null, "not an email")]
    [InlineData(null, "Name <other@example.com>")]
    public async Task Contact_data_that_cannot_work_is_refused_and_nothing_changes(string? phone, string? email)
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        await ChangeUserAsync(advisor.UserId, u => u.UpdateContact("01000000000", "other@example.com", null));

        await RefusedAsync(
            SaveAsync(token, new { phoneNumber = phone, alternateEmail = email }), 400, "INVALID_REQUEST");

        var profile = await GetAsync("advisor/profile", token);
        Assert.Equal(("01000000000", "other@example.com"),
            (profile.Text("phoneNumber"), profile.Text("alternateEmail")));
    }

    [Fact]
    public async Task An_account_without_an_advisor_file_gets_a_clear_answer()
    {
        var token = (await SessionAsync(LoginAsync(await StaffAsync()))).AccessToken;

        await RefusedAsync(SendAsync(HttpMethod.Get, "advisor/profile", token), 404, "ADVISOR_PROFILE_NOT_FOUND");
        await RefusedAsync(SaveAsync(token, new { }), 404, "ADVISOR_PROFILE_NOT_FOUND");
    }

    [Fact]
    public async Task A_student_cannot_save_an_advisor_profile()
    {
        var token = (await SessionAsync(LoginAsync(await StudentAsync()))).AccessToken;

        Assert.Equal(403, (int)(await SaveAsync(token, new { })).StatusCode);
    }

    [Fact]
    public async Task The_bell_counts_the_own_unread_notifications_and_reading_all_clears_it()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (colleague, other) = await SignedInAdvisorAsync();
        await NotifyAsync(advisor.UserId, "أ", "ب");
        await NotifyAsync(colleague.UserId, "ج");

        var page = await GetAsync("notifications", token);
        Assert.Equal((2, 2), (page.Int("unreadCount"), page.List("items").Count));

        await SendAsync(HttpMethod.Post, "notifications/mark-all-read", token);

        Assert.Equal(0, (await GetAsync("notifications", token)).Int("unreadCount"));
        Assert.Equal(1, (await GetAsync("notifications", other)).Int("unreadCount"));
    }

    [Fact]
    public async Task After_a_password_change_the_old_password_no_longer_works()
    {
        var (advisor, token) = await SignedInAdvisorAsync();

        var changed = await PostAsync(
            "change-password", new { currentPassword = Password, newPassword = "another horse" }, token);

        Assert.Equal(200, (int)changed.StatusCode);
        Assert.Equal(401, (int)(await LoginAsync(advisor.User)).StatusCode);
        Assert.Equal(200, (int)(await LoginAsync(advisor.User, "another horse")).StatusCode);
    }

    private Task<HttpResponseMessage> SaveAsync(string token, object contact) =>
        SendAsync(HttpMethod.Put, "advisor/profile", token, contact);

    private Task<int> NotifyAsync(int userId, params string[] titles) => DbAsync(db =>
    {
        db.AddRange(titles.Select(t => Notification.InApp(
            userId, new NotificationContent("RISK_NEW", NotificationCategory.Risk, t, "نص"), UtcNow)));
        return db.SaveChangesAsync(Token);
    });
}

/// <summary>From the first page to a student's file and back, as an advisor walks through the portal.</summary>
[Trait("Task", "T18.3")]
[Trait("Gate", "T18")]
public sealed class AdvisorJourneyTests(SqlServerFixture sql) : AdvisorTest(sql)
{
    [Fact]
    public async Task The_advisor_goes_from_the_dashboard_to_every_part_of_the_students_file()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var student = await StudentOfAsync(advisor);
        await RiskAsync(student);

        var id = Assert.Single((await GetAsync("advisor/dashboard", token)).List("followUp")).Int("studentId");
        Assert.Equal(id, Assert.Single((await GetAsync("advisor/students?isAtRisk=true", token)).List("items"))
            .Int("studentId"));
        string[] parts =
        [
            $"students/{id}/profile", $"students/{id}/progress", $"students/{id}/transcript",
            $"students/{id}/study-plan",
            $"students/{id}/enrollments?semesterId={student.AdmissionSemesterId}",
            $"risks?studentId={id}",
            $"warnings?studentId={id}", $"meetings?studentId={id}", $"notes?studentId={id}",
        ];
        foreach (var part in parts)
        {
            Assert.DoesNotContain(student.NationalId, (await GetAsync(part, token)).GetRawText());
        }

        await EndAssignmentAsync(student);

        foreach (var part in parts)
        {
            await RefusedAsync(SendAsync(HttpMethod.Get, part, token), 404, "NOT_FOUND");
        }

        Assert.Empty((await GetAsync("advisor/dashboard", token)).List("followUp"));
    }
}
