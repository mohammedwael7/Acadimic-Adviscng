using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Infrastructure.Tests.Support;

/// <summary>Runs each test in a transaction that is rolled back, so tests never see each other's rows.</summary>
public abstract class DatabaseTest(SqlServerFixture fixture) : IAsyncLifetime
{
    protected static readonly DateTime Now = new(2026, 9, 20, 8, 0, 0, DateTimeKind.Utc);
    protected static readonly DateOnly Today = new(2026, 9, 20);

    private static int _sequence;
    private AsyncServiceScope _scope;
    private IDbContextTransaction _transaction = null!;

    protected AppDbContext Db { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        _scope = fixture.CreateScope();
        Db = Get<AppDbContext>();
        _transaction = await Db.Database.BeginTransactionAsync(Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _transaction.DisposeAsync();
        await _scope.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected static CancellationToken Token => TestContext.Current.CancellationToken;

    protected T Get<T>() where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

    protected async Task<T> SaveAsync<T>(T entity) where T : class
    {
        Db.Add(entity);
        await Db.SaveChangesAsync(Token);
        return entity;
    }

    /// <summary>Fails unless SQL Server itself rejects the save because of the named constraint or index.</summary>
    protected async Task AssertRejectedAsync(string constraint, object entity)
    {
        Db.Add(entity);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => Db.SaveChangesAsync(Token));
        Assert.Contains(constraint, Assert.IsType<SqlException>(exception.InnerException).Message);
    }

    /// <summary>The same for raw SQL. It proves the rule holds even when the Domain checks are bypassed.</summary>
    protected async Task AssertSqlRejectedAsync(string constraint, FormattableString sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => Db.Database.ExecuteSqlAsync(sql, Token));
        Assert.Contains(constraint, exception.Message);
    }

    protected static int Next() => Interlocked.Increment(ref _sequence);

    protected static User NewStudentUser() => User.CreateStudent($"student{Next()}@test.edu", "hash", "طالب", Now);

    protected Task<Semester> SemesterAsync(Term term = Term.First) =>
        SaveAsync(new Semester("2026/2027", term, Today, Today.AddDays(105)));

    protected Task<Student> StudentAsync(Semester semester) => SaveAsync(NewStudent(semester));

    protected static Student NewStudent(Semester semester) =>
        new(NewStudentUser(), $"{30000000000000 + Next()}", $"T-{Next()}", divisionId: 1, semester.SemesterId);

    protected Task<Advisor> AdvisorAsync() => SaveAsync(new Advisor(
        User.CreateStaff($"advisor{Next()}@test.edu", "hash", "مرشد", RoleName.AcademicAdvisor, Now), departmentId: 1));

    protected Task<Course> CourseAsync() => SaveAsync(
        new Course($"ت {Next()}", "مقرر", 3, CourseScope.Department, courseLevel: 1, departmentId: 1, lectureHours: 3));

    protected async Task<CourseOffering> OfferingAsync(Semester semester, int? capacity = null) =>
        await SaveAsync(new CourseOffering((await CourseAsync()).CourseId, semester.SemesterId, capacity));

    protected Task<RegistrationPeriod> PeriodAsync(Semester semester) => SaveAsync(
        new RegistrationPeriod(semester.SemesterId, PeriodType.Regular, Now.AddDays(-7), Now.AddDays(7)));
}
