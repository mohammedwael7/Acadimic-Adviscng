using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>Rules that Infrastructure applies to every save.</summary>
[Trait("Task", "T03.15")]
public sealed class PersistenceBehaviourTests(SqlServerFixture fixture) : DatabaseTest(fixture)
{
    [Fact]
    public async Task Created_and_updated_times_are_filled()
    {
        var user = await SaveAsync(NewStudentUser());
        Assert.NotEqual(default, user.CreatedAt);
        Assert.Null(user.UpdatedAt);

        user.VerifyEmail(Now);
        await Db.SaveChangesAsync(Token);

        Assert.InRange(user.UpdatedAt!.Value, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
    }

    [Fact]
    public async Task Times_are_read_back_as_utc()
    {
        var user = NewStudentUser();
        user.VerifyEmail(Now);
        await SaveAsync(user);
        Db.ChangeTracker.Clear();

        var read = await Db.Users.SingleAsync(u => u.UserId == user.UserId, Token);

        Assert.Equal(Now, read.EmailVerifiedAt);
        Assert.Equal(DateTimeKind.Utc, read.EmailVerifiedAt!.Value.Kind);
    }

    [Fact]
    public async Task A_deliberate_false_is_not_replaced_by_the_database_default()
    {
        var student = await SaveAsync(NewStudentUser());
        Db.ChangeTracker.Clear();

        Assert.False((await Db.Users.SingleAsync(u => u.UserId == student.UserId, Token)).MustChangePassword);
    }

    [Fact]
    public async Task An_audit_entry_cannot_be_deleted()
    {
        var entry = await SaveAsync(new AuditLog(null, "Seed", "Users", "1", AuditCategory.Admin, Now));

        Db.Remove(entry);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Db.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task An_advising_note_cannot_be_changed()
    {
        var student = await StudentAsync(await SemesterAsync());
        var advisor = await AdvisorAsync();
        var note = await SaveAsync(new AdvisingNote(student.StudentId, advisor.AdvisorId, "ملاحظة", false));

        Db.Entry(note).Property(n => n.NoteText).CurrentValue = "تعديل";

        await Assert.ThrowsAsync<InvalidOperationException>(() => Db.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task Removing_an_improvement_step_deletes_its_row()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var advisor = await AdvisorAsync();
        var warning = await SaveAsync(
            new AcademicWarning(student.StudentId, semester.SemesterId, 1, WarningReason.LowCgpa, 0.9m, Now));
        var plan = new ImprovementPlan(student.StudentId, advisor.AdvisorId, "هدف", Today, warning.WarningId);
        var step = plan.AddStep(ImprovementAction.AdjustLoad, "سبب");
        await SaveAsync(plan);

        plan.RemoveItem(step);
        await Db.SaveChangesAsync(Token);

        Assert.False(await Db.ImprovementPlanItems.AnyAsync(i => i.ImprovementPlanId == plan.ImprovementPlanId, Token));
    }
}

/// <summary>These need two connections, so they commit their own rows instead of rolling back.</summary>
[Trait("Task", "T03.16")]
public sealed class UnitOfWorkTests(SqlServerFixture fixture)
{
    private static readonly DateTime Now = new(2026, 9, 20, 8, 0, 0, DateTimeKind.Utc);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_second_of_two_conflicting_updates_is_refused()
    {
        int offeringId;
        await using (var setup = fixture.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<AppDbContext>();
            var semester = new Semester("2030/2031", Term.First, new(2030, 9, 20), new(2031, 1, 10));
            var course = new Domain.Catalog.Course(
                $"UOW-{Guid.NewGuid():N}"[..20], "مقرر", 3, Domain.Catalog.CourseScope.Department, 1, departmentId: 1);
            db.AddRange(semester, course);
            await db.SaveChangesAsync(Token);
            var offering = new CourseOffering(course.CourseId, semester.SemesterId, capacity: 1);
            db.Add(offering);
            await db.SaveChangesAsync(Token);
            offeringId = offering.OfferingId;
        }

        await using var first = fixture.CreateScope();
        await using var second = fixture.CreateScope();
        (await ReadAsync(first)).Deactivate();
        (await ReadAsync(second)).Deactivate();

        await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Token);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Token));

        Task<CourseOffering> ReadAsync(AsyncServiceScope scope) => scope.ServiceProvider
            .GetRequiredService<AppDbContext>().CourseOfferings.SingleAsync(o => o.OfferingId == offeringId, Token);
    }

    [Fact]
    public async Task A_failure_in_a_transaction_undoes_the_earlier_saves()
    {
        var email = $"{Guid.NewGuid():N}@test.edu";
        await using (var scope = fixture.CreateScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

            await Assert.ThrowsAsync<TimeoutException>(() => unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                users.Add(User.CreateStudent(email, "hash", "طالب", Now));
                await unitOfWork.SaveChangesAsync(token);
                throw new TimeoutException();
            }, Token));
        }

        await using var check = fixture.CreateScope();
        Assert.Null(await check.ServiceProvider.GetRequiredService<IUserRepository>().GetByEmailAsync(email, Token));
    }

    [Fact]
    public async Task A_successful_transaction_is_committed()
    {
        var email = $"{Guid.NewGuid():N}@test.edu";
        await using (var scope = fixture.CreateScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            await unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                users.Add(User.CreateStudent(email, "hash", "طالب", Now));
                await unitOfWork.SaveChangesAsync(token);
            }, Token);
        }

        await using var check = fixture.CreateScope();
        Assert.NotNull(await check.ServiceProvider.GetRequiredService<IUserRepository>().GetByEmailAsync(email, Token));
    }
}
