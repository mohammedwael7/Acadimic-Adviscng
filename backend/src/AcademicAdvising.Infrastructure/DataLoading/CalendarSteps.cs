using AcademicAdvising.Domain.AcademicCalendar;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Infrastructure.DataLoading.ImportSession;

namespace AcademicAdvising.Infrastructure.DataLoading;

internal sealed class SemesterStep : IImportStep
{
    private static readonly CsvFile File =
        new("semesters.csv", "AcademicYear", "Term", "StartDate", "EndDate", "Status");

    private sealed record Row(CsvRow Csv, SemesterKey Key, DateOnly Start, DateOnly End, SemesterStatus Status);

    public IReadOnlyList<CsvFile> Files => [File];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var parsed = rows[File.Name].Select(r => new Row(
            r, new(r.Text("AcademicYear"), r.Choice<Term>("Term")), r.Date("StartDate"), r.Date("EndDate"),
            r.Choice<SemesterStatus>("Status"))).ToList();
        return cancellationToken => ApplyAsync(session, parsed, cancellationToken);
    }

    private static async Task ApplyAsync(ImportSession session, List<Row> rows, CancellationToken cancellationToken)
    {
        var existing = await session.SemestersAsync(cancellationToken);
        var closed = new List<Semester>();
        foreach (var row in Unique(rows, r => r.Key, r => r.Csv))
        {
            Try(row.Csv, () =>
            {
                if (existing.TryGetValue(row.Key, out var semester))
                {
                    if ((semester.StartDate, semester.EndDate) != (row.Start, row.End))
                    {
                        semester.Reschedule(row.Start, row.End);
                    }
                }
                else
                {
                    semester = new Semester(row.Key.AcademicYear, row.Key.Term, row.Start, row.End);
                    session.Db.Add(semester);
                    session.Report(File.Name).Added++;
                }

                if (semester.Status > row.Status)
                {
                    row.Csv.Error($"The semester is already {semester.Status} and cannot go back to {row.Status}.");
                    return;
                }

                if (semester.Status < row.Status && semester.Status == SemesterStatus.Planned)
                {
                    semester.Start();
                }

                if (semester.Status < row.Status)
                {
                    semester.Close();
                    closed.Add(semester);
                }

                if (existing.ContainsKey(row.Key))
                {
                    session.CountExisting(File.Name, semester);
                }
            });
        }

        // The new ids exist only after saving.
        await session.Db.SaveChangesAsync(cancellationToken);
        session.ClosedSemesters.UnionWith(closed.Select(s => s.SemesterId));
    }
}

internal sealed class OfferingStep : IImportStep
{
    private static readonly CsvFile File = new("offerings.csv",
        "CourseCode", "Semester", "Capacity", "PlannedSessions", "SummerOnlyForRetake", "InstructorName");

    private enum YesNo
    {
        No,
        Yes,
    }

    private sealed record Row(
        CsvRow Csv, string Course, SemesterKey Semester, int? Capacity, short? Sessions, bool RetakeOnly,
        string? Instructor);

    public IReadOnlyList<CsvFile> Files => [File];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var parsed = rows[File.Name].Select(r => new Row(
            r, r.Text("CourseCode"), r.Semester("Semester"), r.OptionalNumber<int>("Capacity"),
            r.OptionalNumber<short>("PlannedSessions"), r.OptionalChoice<YesNo>("SummerOnlyForRetake") == YesNo.Yes,
            r.Optional("InstructorName"))).ToList();
        return cancellationToken => ApplyAsync(session, parsed, cancellationToken);
    }

    private static async Task ApplyAsync(ImportSession session, List<Row> rows, CancellationToken cancellationToken)
    {
        var semesters = await session.SemestersAsync(cancellationToken);
        var courses = await session.Db.Courses.ToDictionaryAsync(c => c.CourseKey, cancellationToken);
        var existing = await session.Db.CourseOfferings
            .ToDictionaryAsync(o => (o.CourseId, o.SemesterId), cancellationToken);
        foreach (var row in Unique(rows, r => (r.Course, r.Semester), r => r.Csv))
        {
            var course = Find(row.Csv, courses, row.Course, $"Unknown course '{row.Course}'.");
            var semester = Find(row.Csv, semesters, row.Semester, $"Unknown semester '{row.Semester}'.");
            if (course is null || semester is null)
            {
                continue;
            }

            Try(row.Csv, () =>
            {
                if (existing.TryGetValue((course.CourseId, semester.SemesterId), out var offering))
                {
                    offering.Change(row.Capacity, row.Sessions, row.RetakeOnly, row.Instructor);
                    session.CountExisting(File.Name, offering);
                    return;
                }

                session.Db.Add(new CourseOffering(
                    course.CourseId, semester.SemesterId, row.Capacity, row.Sessions, row.RetakeOnly, row.Instructor));
                session.Report(File.Name).Added++;
            });
        }

        await session.Db.SaveChangesAsync(cancellationToken);
    }
}

internal sealed class RegistrationPeriodStep : IImportStep
{
    private static readonly CsvFile File =
        new("registration-periods.csv", "Semester", "Type", "OpensAt", "ClosesAt", "State");

    private sealed record Row(
        CsvRow Csv, SemesterKey Semester, PeriodType Type, DateTime? Opens, DateTime? Closes, PeriodState State);

    public IReadOnlyList<CsvFile> Files => [File];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var parsed = rows[File.Name].Select(Parse).ToList();
        return cancellationToken => ApplyAsync(session, parsed, cancellationToken);
    }

    /// <summary>The ordinary registration has a usual window. Any other period needs its own dates.</summary>
    private static Row Parse(CsvRow row)
    {
        var type = row.Choice<PeriodType>("Type");
        var isUsual = type == PeriodType.Regular
            && row.Optional("OpensAt") is null && row.Optional("ClosesAt") is null;
        return new(row, row.Semester("Semester"), type, isUsual ? null : row.Time("OpensAt"),
            isUsual ? null : row.Time("ClosesAt"), row.Choice<PeriodState>("State"));
    }

    private static async Task ApplyAsync(ImportSession session, List<Row> rows, CancellationToken cancellationToken)
    {
        var semesters = await session.SemestersAsync(cancellationToken);
        var existing = (await session.Db.RegistrationPeriods.ToListAsync(cancellationToken))
            .ToLookup(p => (p.SemesterId, p.PeriodType));
        foreach (var row in Unique(rows, r => (r.Semester, r.Type), r => r.Csv))
        {
            if (Find(row.Csv, semesters, row.Semester, $"Unknown semester '{row.Semester}'.") is not { } semester)
            {
                continue;
            }

            Try(row.Csv, () =>
            {
                var usual = RegistrationPeriod.UsualWindow(semester.StartDate);
                var (opens, closes) = (row.Opens ?? usual.OpensAt, row.Closes ?? usual.ClosesAt);
                var period = existing[(semester.SemesterId, row.Type)].MaxBy(p => p.ScheduledOpenAt);
                var isNew = period is null;
                if (period is null)
                {
                    period = new RegistrationPeriod(semester.SemesterId, row.Type, opens, closes);
                    session.Db.Add(period);
                    session.Report(File.Name).Added++;
                }
                else if ((period.ScheduledOpenAt, period.ScheduledCloseAt) != (opens, closes))
                {
                    period.Reschedule(opens, closes);
                }

                if (period.State > row.State)
                {
                    row.Csv.Error($"The period is already {period.State} and cannot go back to {row.State}.");
                    return;
                }

                if (period.State < row.State && period.State == PeriodState.Scheduled)
                {
                    period.Open(byUserId: null);
                }

                if (period.State < row.State)
                {
                    period.Close(byUserId: null);
                }

                if (!isNew)
                {
                    session.CountExisting(File.Name, period);
                }
            });
        }

        await session.Db.SaveChangesAsync(cancellationToken);
    }
}
