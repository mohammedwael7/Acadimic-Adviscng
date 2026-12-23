using AcademicAdvising.Application.Common.Jobs;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T10.3")]
public sealed class NotifierTests(SqlServerFixture fixture) : FollowUpTest(fixture)
{
    private static NotificationContent Content(string? key = "EVENT:1") =>
        new("RISK_NEW", NotificationCategory.Risk, "عنوان", "نص", key);

    private async Task NotifyAsync(User user, int times = 1, string? key = "EVENT:1", bool save = true)
    {
        await using var scope = Scope();
        for (var i = 0; i < times; i++)
        {
            await scope.ServiceProvider.GetRequiredService<INotifier>().NotifyAsync(user.UserId, Content(key), Token);
        }

        if (save)
        {
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Token);
        }
    }

    [Fact]
    public async Task An_event_reaches_the_user_in_the_application_and_by_email()
    {
        await NotifyAsync(await UserAsync("user"));

        var rows = await NotificationsAsync();
        Assert.Equal([(NotificationChannel.InApp, DeliveryStatus.Sent), (NotificationChannel.Email, DeliveryStatus.Pending)],
            rows.Select(n => (n.Channel, n.DeliveryStatus)));
        Assert.Equal("user@test.edu", rows[1].ToEmail);
    }

    [Fact]
    public async Task The_same_event_is_not_repeated_before_or_after_saving()
    {
        var user = await UserAsync("user");
        await NotifyAsync(user, times: 2);
        await NotifyAsync(user);
        Assert.Equal(2, (await NotificationsAsync()).Count);

        await NotifyAsync(user, key: "EVENT:2");
        await NotifyAsync(await UserAsync("other"));

        Assert.Equal(6, (await NotificationsAsync()).Count);
    }

    [Fact]
    public async Task Nothing_is_saved_without_the_action_that_caused_it()
    {
        await NotifyAsync(await UserAsync("user"), save: false);

        Assert.Empty(await NotificationsAsync());
    }

    [Theory]
    [InlineData(false, true, true, "البريد لم يتم التحقق منه")]
    [InlineData(true, false, true, "المستخدم أوقف إشعارات البريد")]
    [InlineData(true, true, false, "الحساب غير مفعل")]
    public async Task An_email_that_must_not_be_sent_is_skipped_with_a_reason(
        bool verified, bool wantsEmail, bool active, string reason)
    {
        var user = await UserAsync("user", verified, wantsEmail);
        if (!active)
        {
            await DbAsync(async db =>
            {
                (await db.Users.SingleAsync(u => u.UserId == user.UserId, Token)).Deactivate();
                return await db.SaveChangesAsync(Token);
            });
        }

        await NotifyAsync(user);

        var rows = await NotificationsAsync();
        Assert.Equal(DeliveryStatus.Sent, rows[0].DeliveryStatus);
        Assert.Equal((DeliveryStatus.Skipped, reason, null), (rows[1].DeliveryStatus, rows[1].FailureReason, rows[1].ToEmail));
    }
}

[Trait("Task", "T10.4")]
public sealed class EmailDispatchTests(SqlServerFixture fixture) : FollowUpTest(fixture)
{
    private Task<EmailBatch> SendAsync() => RunAsync<SendDueEmails, EmailBatch>(new());

    private async Task<Notification> EmailAsync(string to) => await SaveAsync(Notification.ByEmail(
        (await UserAsync(to)).UserId, $"{to}@test.edu",
        new("RISK_NEW", NotificationCategory.Risk, $"عنوان {to}", "نص")));

    [Fact]
    public async Task A_waiting_email_is_sent_once()
    {
        await EmailAsync("a");

        Assert.Equal(new EmailBatch(1, 0), await SendAsync());
        Assert.Equal(new EmailBatch(0, 0), await SendAsync());

        Assert.Equal(new EmailMessage("a@test.edu", "عنوان a", "نص"), Assert.Single(Mail.Sent));
        var row = Assert.Single(await NotificationsAsync());
        Assert.Equal((DeliveryStatus.Sent, 1, (DateTime?)Clock.Now), (row.DeliveryStatus, row.AttemptCount, row.SentAt));
    }

    [Fact]
    public async Task One_refused_email_does_not_stop_the_others()
    {
        await EmailAsync("bad");
        await EmailAsync("good");
        Mail.Refuses = m => m.To.StartsWith("bad");

        Assert.Equal(new EmailBatch(1, 1), await SendAsync());

        var bad = (await NotificationsAsync())[0];
        Assert.Equal((DeliveryStatus.Failed, 300), (bad.DeliveryStatus, bad.FailureReason!.Length));
    }

    [Fact]
    public async Task A_failed_email_waits_longer_each_time_and_stops_after_five_attempts()
    {
        await EmailAsync("a");
        Mail.Refuses = _ => true;
        await SendAsync();

        foreach (var minutes in new[] { 5, 10, 20, 40 })
        {
            Clock.Now = Clock.Now.AddMinutes(minutes).AddSeconds(-1);
            Assert.Equal(new EmailBatch(0, 0), await SendAsync());
            Clock.Now = Clock.Now.AddSeconds(1);
            Assert.Equal(new EmailBatch(0, 1), await SendAsync());
        }

        Clock.Now = Clock.Now.AddDays(30);
        Assert.Equal(new EmailBatch(0, 0), await SendAsync());
        Assert.Equal(5, Mail.Attempts);
    }

    [Fact]
    public async Task A_mail_server_that_is_down_is_not_asked_for_every_email()
    {
        foreach (var name in new[] { "a", "b", "c", "d", "e" })
        {
            await EmailAsync(name);
        }

        Mail.Refuses = _ => true;

        Assert.Equal(new EmailBatch(0, 3), await SendAsync());
        Assert.Equal(2, (await NotificationsAsync()).Count(n => n.DeliveryStatus == DeliveryStatus.Pending));
    }

    [Fact]
    public async Task A_second_server_does_not_send_the_same_emails()
    {
        await EmailAsync("a");
        await using var scope = Scope();
        await using (await scope.ServiceProvider.GetRequiredService<IJobLock>().TryAcquireAsync("email", Token))
        {
            Assert.Equal(new EmailBatch(0, 0), await SendAsync());
        }

        Assert.Equal(new EmailBatch(1, 0), await SendAsync());
    }
}

[Trait("Task", "T10.4")]
public sealed class NoMailServerTests(SqlServerFixture fixture) : FollowUpTest(fixture, withMailServer: false)
{
    [Fact]
    public async Task Without_a_mail_server_the_application_still_notifies()
    {
        var user = await UserAsync("user");
        await using (var scope = Scope())
        {
            await scope.ServiceProvider.GetRequiredService<INotifier>()
                .NotifyAsync(user.UserId, new("RISK_NEW", NotificationCategory.Risk, "عنوان", "نص"), Token);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Token);
        }

        Assert.Equal(new EmailBatch(0, 0), await RunAsync<SendDueEmails, EmailBatch>(new()));
        Assert.Equal(
            [(DeliveryStatus.Sent, null), (DeliveryStatus.Skipped, "خدمة البريد غير مفعلة")],
            (await NotificationsAsync()).Select(n => (n.DeliveryStatus, n.FailureReason)));
        Assert.Equal(0, Mail.Attempts);
    }
}
