using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Infrastructure.DataLoading.ImportSession;

namespace AcademicAdvising.Infrastructure.DataLoading;

/// <summary>
/// Registrations and results. The file gives scores, and the system works out the grade and the points. Loading
/// a result does not publish it to the student.
/// </summary>
internal sealed class AcademicRecordStep : IImportStep
{
    private static readonly CsvFile File = new("academic-records.csv",
        "StudentCode", "CourseCode", "Semester", "Outcome", "Total", "FinalTheory", "FinalPractical");

    private enum Outcome
    {
        Registered,
        Graded,
        Absent,
        Deprived,
    }

    private sealed record Row(
        CsvRow Csv, string Student, string Course, SemesterKey Semester, Outcome Outcome, decimal? Total,
        decimal? Theory, decimal? Practical);

    private sealed record Lookups(
        Dictionary<string, Student> Students, Dictionary<string, Course> Courses,
        Dictionary<SemesterKey, Semester> Semesters, Dictionary<(int Course, int Semester), CourseOffering> Offerings,
        ILookup<(int Student, int Course), Enrollment> Enrollments, IReadOnlyList<GradeScale> Scale,
        IReadOnlyList<AcademicRule> Rules, User Admin, Dictionary<(int Student, int Course), byte> PlanHours);

    public IReadOnlyList<CsvFile> Files => [File];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var parsed = rows[File.Name].ConvertAll(r =>
        {
            var outcome = r.Choice<Outcome>("Outcome");
            var row = new Row(
                r, r.Text("StudentCode"), r.Text("CourseCode"), r.Semester("Semester"), outcome,
                r.OptionalNumber<decimal>("Total"), r.OptionalNumber<decimal>("FinalTheory"),
                r.OptionalNumber<decimal>("FinalPractical"));
            if (outcome == Outcome.Graded && (row.Total is null || row.Theory is null))
            {
                r.Error("A graded course needs Total and FinalTheory.");
            }
            else if (outcome != Outcome.Graded && (row.Total ?? row.Theory ?? row.Practical) is not null)
            {
                r.Error($"A course that is {outcome} has no scores.");
            }

            return row;
        });
        return cancellationToken => ApplyAsync(session, parsed, cancellationToken);
    }

    private static async Task ApplyAsync(ImportSession session, List<Row> rows, CancellationToken cancellationToken)
    {
        if (rows.Count == 0 || await session.AdminAsync(rows[0].Csv, cancellationToken) is not { } admin)
        {
            return;
        }

        var students = await session.Db.Students.ToDictionaryAsync(s => s.StudentNumber, cancellationToken);
        var lookups = new Lookups(
            students,
            await session.Db.Courses.ToDictionaryAsync(c => c.CourseKey, cancellationToken),
            await session.SemestersAsync(cancellationToken),
            await session.Db.CourseOfferings.ToDictionaryAsync(o => (o.CourseId, o.SemesterId), cancellationToken),
            (await session.Db.Enrollments.Include(e => e.Semester).ToListAsync(cancellationToken))
                .ToLookup(e => (e.StudentId, e.CourseId)),
            await session.Db.GradeScales.ToListAsync(cancellationToken),
            await session.Db.AcademicRules.AsNoTracking().Where(r => r.IsActive).ToListAsync(cancellationToken),
            admin,
            await PlanHoursAsync(
                session.Db,
                [.. rows.Select(r => r.Student).Distinct().Where(students.ContainsKey).Select(s => students[s].StudentId)],
                cancellationToken));
        var known = Unique(rows, r => (r.Student, r.Course, r.Semester), r => r.Csv)
            .Select(row => (
                Row: row,
                Student: Find(row.Csv, lookups.Students, row.Student, "Unknown student code."),
                Course: Find(row.Csv, lookups.Courses, row.Course, $"Unknown course '{row.Course}'."),
                Semester: Find(row.Csv, lookups.Semesters, row.Semester, $"Unknown semester '{row.Semester}'.")))
            .ToList();
        foreach (var attempts in known.Where(k => k is { Student: not null, Course: not null, Semester: not null })
            .GroupBy(k => (k.Student, k.Course)))
        {
            // Oldest first, whatever the order of the file, because each attempt depends on the ones before it.
            var earlier = lookups.Enrollments[(attempts.Key.Student!.StudentId, attempts.Key.Course!.CourseId)]
                .Select(e => (e.Semester.StartDate, Enrollment: e)).ToList();
            foreach (var (row, student, course, semester) in attempts.OrderBy(k => k.Semester!.StartDate))
            {
                Try(row.Csv, () => ApplyRow(session, lookups, row, student!, course!, semester!, earlier));
            }
        }

        await session.Db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<Dictionary<(int Student, int Course), byte>> PlanHoursAsync(
        AppDbContext db, List<int> studentIds, CancellationToken cancellationToken)
    {
        var plans = await CurrentPlans.OfAsync(db, studentIds, cancellationToken);
        var planIds = plans.SelectMany(p => p).Distinct().ToList();
        var courses = (await db.StudyPlanCourses.AsNoTracking().Where(c => planIds.Contains(c.StudyPlanId))
            .Select(c => new { c.StudyPlanId, c.CourseId, c.CreditHours }).ToListAsync(cancellationToken))
            .ToLookup(c => c.StudyPlanId);
        var hours = new Dictionary<(int, int), byte>();
        foreach (var (studentId, course) in plans.SelectMany(p => p.SelectMany(id => courses[id]), (p, c) => (p.Key, c)))
        {
            hours[(studentId, course.CourseId)] = course.CreditHours;
        }

        return hours;
    }

    private static void ApplyRow(
        ImportSession session, Lookups lookups, Row row, Student student, Course course, Semester semester,
        List<(DateOnly StartDate, Enrollment Enrollment)> attempts)
    {
        var existing = attempts.SingleOrDefault(a => a.StartDate == semester.StartDate).Enrollment;
        if (existing is not null)
        {
            ApplyExisting(session, lookups, row, course, semester, existing);
            return;
        }

        var counted = attempts.Where(a => a.Enrollment.Status != EnrollmentStatus.Dropped).ToList();
        if (counted.Any(a => a.StartDate > semester.StartDate))
        {
            row.Csv.Error("The student has a later attempt at this course, so an older one cannot be added.");
            return;
        }

        if (counted.Any(a => IsPassed(lookups, a.Enrollment)))
        {
            row.Csv.Error("The student has already passed this course.");
            return;
        }

        if (counted.Any(a => a.Enrollment.Status == EnrollmentStatus.Registered))
        {
            row.Csv.Error("The student's previous attempt at this course has no result yet.");
            return;
        }

        if (semester.Status == SemesterStatus.Planned)
        {
            row.Csv.Error($"{row.Semester} has not started.");
            return;
        }

        if (semester.Status == SemesterStatus.Closed && row.Outcome == Outcome.Registered)
        {
            row.Csv.Error($"{row.Semester} is closed, so the course needs a result.");
            return;
        }

        if (!lookups.Offerings.TryGetValue((course.CourseId, semester.SemesterId), out var offering))
        {
            row.Csv.Error($"'{row.Course}' is not offered in {row.Semester}. Add it to offerings.csv.");
            return;
        }

        // A course outside the student's plans, such as one taken before changing the program, has its catalog hours.
        var hours = lookups.PlanHours.GetValueOrDefault((student.StudentId, course.CourseId), course.CreditHours);
        var enrollment = Enrollment.Register(
            student.StudentId, offering, hours, (byte)(counted.Count + 1), lookups.Admin.UserId,
            EnrollmentMode.Assisted);
        SetResult(session, lookups, row, course, semester, enrollment);
        session.Db.Add(enrollment);
        attempts.Add((semester.StartDate, enrollment));
        session.StudentsToRecalculate.Add(student.StudentId);
        session.Report(File.Name).Added++;
    }

    private static void ApplyExisting(
        ImportSession session, Lookups lookups, Row row, Course course, Semester semester, Enrollment existing)
    {
        if (existing.Status == EnrollmentStatus.Registered)
        {
            if (row.Outcome == Outcome.Registered)
            {
                session.Report(File.Name).Unchanged++;
                return;
            }

            SetResult(session, lookups, row, course, semester, existing);
            session.StudentsToRecalculate.Add(existing.StudentId);
            session.Report(File.Name).Updated++;
            return;
        }

        var isSame = row.Outcome switch
        {
            Outcome.Graded => existing.Status == EnrollmentStatus.Completed
                && (existing.TotalScorePct, existing.FinalWrittenScore, existing.PracticalScore)
                    == (row.Total, row.Theory, row.Practical),
            Outcome.Absent => existing.GradeLetter == GradeScale.Absent,
            Outcome.Deprived => existing.Status == EnrollmentStatus.Deprived,
            _ => false,
        };
        if (isSame)
        {
            session.Report(File.Name).Unchanged++;
        }
        else
        {
            row.Csv.Error("The course already has a different result. An import does not correct results.");
        }
    }

    private static void SetResult(
        ImportSession session, Lookups lookups, Row row, Course course, Semester semester, Enrollment enrollment)
    {
        switch (row.Outcome)
        {
            case Outcome.Graded:
                var rules = RulesOf(lookups, semester);
                if (row.Practical > (course.HasPractical ? rules.Int(AcademicRuleCodes.FinalPracticalMax) : 0))
                {
                    row.Csv.Error("FinalPractical is above its full mark, or the course has no practical.");
                    return;
                }

                var result = GradeCalculator.Calculate(
                    lookups.Scale, rules, course.HasPractical, row.Total!.Value, row.Theory!.Value);
                enrollment.Complete(result.Grade, result.Points, row.Total, row.Theory, row.Practical, session.Now);
                break;
            case Outcome.Absent:
                var absent = GradeCalculator.Absent(lookups.Scale);
                enrollment.Complete(absent.Grade, absent.Points, null, null, null, session.Now);
                break;
            case Outcome.Deprived:
                enrollment.Deprive(lookups.Scale.Single(g => g.GradeLetter == GradeScale.Deprived), session.Now);
                break;
        }
    }

    // The marks of Art. 19 are the same for every program, so only the faculty's rules are read.
    private static RuleSet RulesOf(Lookups lookups, Semester semester)
    {
        var starts = lookups.Semesters.Values.ToDictionary(s => s.SemesterId, s => s.StartDate);
        return new(lookups.Rules
            .Where(r => r.ProgramId is null)
            .Select(r => (Rule: r, Start: r.EffectiveFromSemesterId is { } id ? starts[id] : DateOnly.MinValue))
            .Where(r => r.Start <= semester.StartDate)
            .OrderBy(r => r.Start).Select(r => r.Rule));
    }

    private static bool IsPassed(Lookups lookups, Enrollment enrollment) =>
        enrollment.GradeLetter is { } letter && lookups.Scale.Single(g => g.GradeLetter == letter).IsPassing;
}
