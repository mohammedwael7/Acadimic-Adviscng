using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.Registration;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class RegistrationStore(AppDbContext context) : IRegistrationStore
{
    public Task LockStudentAsync(int studentId, CancellationToken cancellationToken = default)
    {
        RequireTransaction();
        return context.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM [Students] WITH (UPDLOCK, ROWLOCK) WHERE [StudentId] = {studentId}", cancellationToken);
    }

    public async Task LockOfferingsAsync(
        int semesterId, IReadOnlyCollection<int> courseIds, CancellationToken cancellationToken = default)
    {
        RequireTransaction();
        var offerings = await context.CourseOfferings
            .Where(o => o.SemesterId == semesterId && courseIds.Contains(o.CourseId))
            .Select(o => o.OfferingId).ToListAsync(cancellationToken);

        // One by one and in the same order for everybody. One statement could lock them in any order, and two
        // students with the same courses could then block each other forever.
        foreach (var id in offerings.Order())
        {
            await context.Database.ExecuteSqlAsync(
                $"SELECT 1 FROM [CourseOfferings] WITH (UPDLOCK, ROWLOCK) WHERE [OfferingId] = {id}",
                cancellationToken);
        }
    }

    public Task<int?> GetStudentIdAsync(int requestId, CancellationToken cancellationToken = default) =>
        context.RegistrationRequests.Where(r => r.RequestId == requestId).Select(r => (int?)r.StudentId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<RegistrationRequest?> GetAsync(int requestId, CancellationToken cancellationToken = default) =>
        context.RegistrationRequests.Include(r => r.Items).Include(r => r.ValidationResults)
            .Include(r => r.Semester).Include(r => r.Period).AsSplitQuery()
            .SingleOrDefaultAsync(r => r.RequestId == requestId, cancellationToken);

    public Task<int?> GetDraftIdAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default) =>
        context.RegistrationRequests
            .Where(r => r.StudentId == studentId && r.SemesterId == semesterId && r.Status == RequestStatus.Draft)
            .Select(r => (int?)r.RequestId).SingleOrDefaultAsync(cancellationToken);

    public byte[] VersionOf(RegistrationRequest request) =>
        context.Entry(request).Property<byte[]>("RowVersion").CurrentValue;

    public void MarkChanged(RegistrationRequest request) =>
        context.Entry(request).Property(r => r.UpdatedAt).IsModified = true;

    public async Task<IReadOnlyList<Enrollment>> GetEnrollmentsAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default) =>
        await context.Enrollments.Where(e => e.StudentId == studentId && e.SemesterId == semesterId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CourseOffering>> GetOfferingsAsync(
        int semesterId, IReadOnlyCollection<int> courseIds, CancellationToken cancellationToken = default) =>
        await context.CourseOfferings.AsNoTracking()
            .Where(o => o.SemesterId == semesterId && courseIds.Contains(o.CourseId)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> CountAttemptsAsync(
        int studentId, IReadOnlyCollection<int> courseIds, CancellationToken cancellationToken = default) =>
        await context.Enrollments
            .Where(e => e.StudentId == studentId && courseIds.Contains(e.CourseId)
                && e.Status != EnrollmentStatus.Dropped)
            .GroupBy(e => e.CourseId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);

    public Task<RegistrationPeriod?> GetPeriodAsync(int periodId, CancellationToken cancellationToken = default) =>
        context.RegistrationPeriods.SingleOrDefaultAsync(p => p.PeriodId == periodId, cancellationToken);

    public void Add(RegistrationPeriod period) => context.RegistrationPeriods.Add(period);

    public void Add(AuditLog entry) => context.AuditLogs.Add(entry);

    public void Add(Notification notification) => context.Notifications.Add(notification);

    private void RequireTransaction()
    {
        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Locking a row needs a transaction.");
        }
    }
}
