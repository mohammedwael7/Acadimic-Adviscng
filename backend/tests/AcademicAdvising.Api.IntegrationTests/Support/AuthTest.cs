using System.Net.Http.Json;
using System.Text.Json;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests.Support;

public sealed record Session(string AccessToken, int ExpiresInSeconds, string RefreshToken, SessionUser User);

public sealed record SessionUser(int UserId, string FullName, string Role, bool MustChangePassword);

/// <summary>
/// The real API on a real database, with a clock that the test moves. The tests share the database, so each one
/// creates its own accounts.
/// </summary>
public abstract class AuthTest : IDisposable
{
    protected const string Password = "correct horse";
    protected const string WrongPassword = "wrong horse";

    private static readonly SemaphoreSlim SemesterLock = new(1);
    private static int _sequence;

    protected AuthTest(SqlServerFixture sql, FakeMailServer? mail = null)
        : this(sql.ConnectionString, mail)
    {
    }

    protected AuthTest(string connection, FakeMailServer? mail = null)
    {
        // Starts at the real time, because the token check of ASP.NET Core always uses the real clock.
        Clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        Host = new ApiHost { Clock = Clock, Mail = mail }
            .With($"ConnectionStrings:{DependencyInjection.ConnectionStringName}", connection)
            .With("RateLimiting:Login:PermitLimit", "1000");
        if (mail is not null)
        {
            Host.With("Email:Host", "mail.test").With("Email:FromAddress", "advising@test.edu");
        }

        Client = Host.Https();
    }

    protected FakeTimeProvider Clock { get; }

    protected ApiHost Host { get; }

    protected HttpClient Client { get; }

    private DateTime Now => Clock.GetUtcNow().UtcDateTime;

    public void Dispose()
    {
        Client.Dispose();
        Host.Dispose();
        GC.SuppressFinalize(this);
    }

    protected async Task<T> DbAsync<T>(Func<AppDbContext, Task<T>> work)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected Task ChangeUserAsync(int userId, Action<User> change) => DbAsync(async db =>
    {
        change(await db.Users.Include(u => u.UserRoles).SingleAsync(u => u.UserId == userId, Token));
        return await db.SaveChangesAsync(Token);
    });

    protected Task<List<string>> AuditAsync(int affectedUserId) => DbAsync(db => db.AuditLogs
        .Where(a => a.AffectedUserId == affectedUserId).OrderBy(a => a.AuditLogId).Select(a => a.Action)
        .ToListAsync(Token));

    protected async Task<User> StaffAsync(RoleName role = RoleName.AcademicAdvisor, bool temporaryPassword = false)
    {
        var hash = Hash(Password);
        var user = User.CreateStaff($"staff{Next()}@test.edu", hash, "عضو هيئة تدريس", role, Now);
        if (!temporaryPassword)
        {
            user.ChangePassword(hash);
        }

        return await SaveAsync(user);
    }

    protected async Task<Advisor> AdvisorAsync() =>
        await DbAsync(async db =>
        {
            var user = User.CreateStaff($"advisor{Next()}@test.edu", Hash(Password), "مرشد", RoleName.AcademicAdvisor, Now);
            user.ChangePassword(Hash(Password));
            var advisor = new Advisor(user, departmentId: 1);
            db.Add(advisor);
            await db.SaveChangesAsync(Token);
            return advisor;
        });

    protected async Task<Student> StudentAsync()
    {
        var semesterId = await SemesterIdAsync();
        var number = Next();
        var code = $"CODE-{number}";
        var user = User.CreateStudent($"student{number}@test.edu", Hash(code), $"طالب {number}", Now);
        return await SaveAsync(new Student(
            user, $"{29800000000000 + number}", code, divisionId: 1, semesterId, Gender.Female, "مصرية"));
    }

    protected Task<AdvisorAssignment> AssignAsync(Student student, Advisor advisor) => SaveAsync(
        new AdvisorAssignment(student.StudentId, advisor.AdvisorId, new DateOnly(2026, 9, 20), advisor.UserId));

    protected Task<HttpResponseMessage> PostAsync(string path, object body, string? accessToken = null) =>
        SendAsync(HttpMethod.Post, $"auth/{path}", accessToken, body);

    protected async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, string? accessToken = null, object? body = null)
    {
        using var request = new HttpRequestMessage(method, $"/api/v1/{path}");
        request.Content = body is null ? null : JsonContent.Create(body);
        request.Headers.Authorization = accessToken is null ? null : new("Bearer", accessToken);
        return await Client.SendAsync(request, Token);
    }

    protected Task<HttpResponseMessage> LoginAsync(User staff, string password = Password) =>
        PostAsync("staff/login", new { email = staff.Email, password });

    protected Task<HttpResponseMessage> LoginAsync(Student student, string? code = null) =>
        PostAsync("student/login", new { nationalId = student.NationalId, studentCode = code ?? student.StudentNumber });

    protected Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        PostAsync("refresh", new { refreshToken });

    protected static async Task<Session> SessionAsync(Task<HttpResponseMessage> sending)
    {
        var response = await sending;
        Assert.Equal(200, (int)response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Session>(Token))!;
    }

    protected static async Task<JsonElement> RefusedAsync(Task<HttpResponseMessage> sending, int status, string code) =>
        await (await sending).ProblemAsync(status, code);

    protected static int Next() => Interlocked.Increment(ref _sequence);

    private string Hash(string secret) => Host.Services.GetRequiredService<IPasswordHasher>().Hash(secret);

    private Task<T> SaveAsync<T>(T entity) where T : class => DbAsync(async db =>
    {
        db.Add(entity);
        await db.SaveChangesAsync(Token);
        return entity;
    });

    private async Task<int> SemesterIdAsync()
    {
        await SemesterLock.WaitAsync(Token);
        try
        {
            return await DbAsync(db => db.Semesters.Select(s => (int?)s.SemesterId).FirstOrDefaultAsync(Token))
                ?? (await SaveAsync(new Semester("2026/2027", Term.First, new(2026, 9, 20), new(2027, 1, 14))))
                    .SemesterId;
        }
        finally
        {
            SemesterLock.Release();
        }
    }
}
