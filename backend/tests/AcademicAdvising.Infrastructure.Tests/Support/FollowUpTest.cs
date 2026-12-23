using System.Collections.Concurrent;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Infrastructure.Tests.Support;

/// <summary>Remembers the emails instead of sending them, and fails when a test says so.</summary>
public sealed class FakeMailServer : IEmailSender
{
    public ConcurrentQueue<EmailMessage> Sent { get; } = [];

    /// <summary>Refuses the emails it answers true for.</summary>
    public Func<EmailMessage, bool> Refuses { get; set; } = _ => false;

    public int Attempts { get; private set; }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Attempts++;
        if (Refuses(message))
        {
            throw new EmailDeliveryException(new string('x', 400));
        }

        Sent.Enqueue(message);
        return Task.CompletedTask;
    }
}

public sealed class MovableClock(DateTime start) : TimeProvider
{
    public DateTime Now { get; set; } = start;

    public override DateTimeOffset GetUtcNow() => new(Now);
}

/// <summary>
/// The whole application on its own database, because jobs commit their own transactions. The mail server and the
/// clock belong to the test.
/// </summary>
public abstract class FollowUpTest(SqlServerFixture fixture, bool withMailServer = true) : IAsyncLifetime
{
    private ServiceProvider _services = null!;

    protected static CancellationToken Token => TestContext.Current.CancellationToken;

    protected FakeMailServer Mail { get; } = new();

    protected MovableClock Clock { get; } = new(new(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc));

    public async ValueTask InitializeAsync() => _services = await fixture.CreateApplicationAsync(
        services => services.AddSingleton<IEmailSender>(Mail).AddSingleton<TimeProvider>(Clock),
        withMailServer ? [("Email:Host", "mail.test"), ("Email:FromAddress", "advising@test.edu")] : []);

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected AsyncServiceScope Scope() => _services.CreateAsyncScope();

    protected async Task<T> DbAsync<T>(Func<AppDbContext, Task<T>> work)
    {
        await using var scope = Scope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected Task<T> SaveAsync<T>(T entity) where T : class => DbAsync(async db =>
    {
        db.Add(entity);
        await db.SaveChangesAsync(Token);
        return entity;
    });

    protected async Task<TResult> RunAsync<TCommand, TResult>(TCommand command)
    {
        await using var scope = Scope();
        return (await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>()
            .HandleAsync(command, Token)).Value;
    }

    protected Task<User> UserAsync(string name, bool verified = true, bool wantsEmail = true)
    {
        var user = User.CreateStaff($"{name}@test.edu", "hash", name, RoleName.AcademicAdvisor, Clock.Now);
        user.SetEmailNotifications(wantsEmail);
        if (verified)
        {
            user.VerifyEmail(Clock.Now);
        }

        return SaveAsync(user);
    }

    protected Task<List<Notification>> NotificationsAsync() => DbAsync(db =>
        db.Notifications.AsNoTracking().OrderBy(n => n.NotificationId).ToListAsync(Token));
}
