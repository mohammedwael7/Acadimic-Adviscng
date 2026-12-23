using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Risk;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class RiskRepository(AppDbContext context) : IRiskRepository
{
    public Task<Semester?> GetSemesterToCheckAsync(CancellationToken cancellationToken = default) =>
        context.Semesters.AsNoTracking().Where(s => s.Status != SemesterStatus.Planned)
            .OrderByDescending(s => s.Status == SemesterStatus.InProgress).ThenByDescending(s => s.StartDate)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasFinishedRunAsync(
        RunTrigger trigger, DateTime since, CancellationToken cancellationToken = default) =>
        context.RiskDetectionRuns.AnyAsync(
            r => r.TriggerType == trigger && r.FinishedAt != null && r.StartedAt >= since, cancellationToken);

    public async Task<IReadOnlyList<int>> GetActiveStudentIdsAsync(CancellationToken cancellationToken = default) =>
        await context.Students.Where(s => s.Status == StudentStatus.Active).OrderBy(s => s.StudentId)
            .Select(s => s.StudentId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RiskCandidate>> GetCandidatesAsync(
        IReadOnlyCollection<int> studentIds, Semester semester, CancellationToken cancellationToken = default)
    {
        var students = await context.Students
            .Where(s => studentIds.Contains(s.StudentId))
            .Select(s => new
            {
                s.StudentId,
                s.UserId,
                s.User.FullNameAr,
                s.ProgramId,
                s.AcademicLevel,
                AdvisorUserId = context.AdvisorAssignments
                    .Where(a => a.StudentId == s.StudentId && a.EffectiveTo == null && a.Advisor.IsActive)
                    .Select(a => (int?)a.Advisor.UserId).SingleOrDefault(),
            })
            .ToListAsync(cancellationToken);
        var published = await PublishedResults.LoadAsync(context, cancellationToken);
        var summaries = (await context.StudentSemesterSummaries
            .Where(s => studentIds.Contains(s.StudentId))
            .OrderBy(s => s.Semester.StartDate)
            .Select(s => new
            {
                s.StudentId,
                s.SemesterId,
                s.Semester.Term,
                s.CumulativeGpa,
                s.AcademicLevel,
                s.StandingCode,
            })
            .ToListAsync(cancellationToken)).ToLookup(s => s.StudentId);
        var enrollments = (await context.Enrollments
            .Where(e => studentIds.Contains(e.StudentId) && e.Status != EnrollmentStatus.Dropped)
            .OrderBy(e => e.EnrollmentId)
            .Select(e => new
            {
                e.StudentId,
                e.SemesterId,
                Course = new CourseName(e.CourseId, e.Course.CourseCode, e.Course.TitleAr),
                HasResult = e.GradeLetter != null,
                Passed = e.Grade != null && e.Grade.IsPassing,
            })
            .ToListAsync(cancellationToken)).ToLookup(e => e.StudentId);
        var warnings = (await context.AcademicWarnings
            .Where(w => studentIds.Contains(w.StudentId) && w.Status == WarningStatus.Active)
            .Select(w => new { w.StudentId, w.SemesterId, w.WarningNumber, w.ReasonCode })
            .ToListAsync(cancellationToken)).ToLookup(w => w.StudentId);
        var planned = await GetTermCoursesAsync(studentIds, semester, cancellationToken);

        return
        [
            .. from student in students
               let facts = new StudentFacts(
                   student.StudentId,
                   [.. PublishedSemesters(student.StudentId, student.ProgramId)],
                   [.. enrollments[student.StudentId].Select(e => new CourseAttempt(e.Course,
                       !e.HasResult || !published.Has(e.SemesterId, ResultType.Final, student.ProgramId)
                           ? AttemptOutcome.Pending
                           : e.Passed ? AttemptOutcome.Passed : AttemptOutcome.Failed))],
                   [.. warnings[student.StudentId]
                       .Where(w => w.ReasonCode != WarningReason.LowCgpa
                           || published.Has(w.SemesterId, ResultType.CumulativeGpa, student.ProgramId))
                       .Select(w => w.WarningNumber)],
                   [.. planned[student.StudentId].Where(c => c.Level == student.AcademicLevel).Select(c => c.Course)])
               select new RiskCandidate(
                   facts, student.ProgramId, student.UserId, student.FullNameAr, student.AdvisorUserId),
        ];

        IEnumerable<SemesterFact> PublishedSemesters(int studentId, int? programId)
        {
            var previousIsPublished = true;
            foreach (var row in summaries[studentId])
            {
                var isPublished = published.Has(row.SemesterId, ResultType.CumulativeGpa, programId);
                if (isPublished)
                {
                    yield return new(
                        row.Term, row.CumulativeGpa, row.AcademicLevel, row.StandingCode, previousIsPublished);
                }

                previousIsPublished = isPublished;
            }
        }
    }

    public async Task<IReadOnlyList<AcademicRisk>> GetOpenAsync(
        IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken = default) =>
        await context.AcademicRisks
            .Where(r => studentIds.Contains(r.StudentId) && r.Status != RiskStatus.Resolved)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AcademicRisk>> GetForStudentAsync(
        int studentId, bool? isOpen, CancellationToken cancellationToken = default)
    {
        var risks = await context.AcademicRisks.AsNoTracking()
            .Where(r => r.StudentId == studentId && (isOpen == null || r.Status != RiskStatus.Resolved == isOpen))
            .ToListAsync(cancellationToken);

        // Sorted here, because the database stores the severity as text.
        return [.. risks.OrderByDescending(r => r.IsOpen).ThenByDescending(r => r.Severity)
            .ThenByDescending(r => r.DetectedAt).ThenBy(r => r.RiskId)];
    }

    public async Task<IReadOnlyList<WarningRow>> GetWarningsAsync(
        int studentId, CancellationToken cancellationToken = default)
    {
        var programId = await context.Students.Where(s => s.StudentId == studentId).Select(s => s.ProgramId)
            .SingleAsync(cancellationToken);
        var published = await PublishedResults.LoadAsync(context, cancellationToken);
        var warnings = await context.AcademicWarnings.AsNoTracking().Where(w => w.StudentId == studentId)
            .OrderByDescending(w => w.IssuedAt).ThenByDescending(w => w.WarningId).ToListAsync(cancellationToken);
        return [.. warnings.Select(w => new WarningRow(
            w, published.Has(w.SemesterId, ResultType.CumulativeGpa, programId)))];
    }

    public void Add(RiskDetectionRun run) => context.RiskDetectionRuns.Add(run);

    public void Add(AcademicRisk risk) => context.AcademicRisks.Add(risk);

    /// <summary>The required courses of this term in each student's plans, at every level, with what they need.</summary>
    private async Task<ILookup<int, (byte? Level, PlannedCourse Course)>> GetTermCoursesAsync(
        IReadOnlyCollection<int> studentIds, Semester semester, CancellationToken cancellationToken)
    {
        // Plans put no course in the summer, so the summer has no such risk.
        byte? term = semester.Term switch { Term.First => 1, Term.Second => 2, _ => null };

        // The latest plan of each kind counts, as in CurriculumRepository.
        var assigned = await context.StudentStudyPlans
            .Where(p => studentIds.Contains(p.StudentId))
            .OrderByDescending(p => p.EffectiveFrom).ThenByDescending(p => p.StudentStudyPlanId)
            .Select(p => new { p.StudentId, p.StudyPlanId, IsProgramPlan = p.StudyPlan.ProgramId != null })
            .ToListAsync(cancellationToken);
        var plans = assigned.DistinctBy(p => (p.StudentId, p.IsProgramPlan)).ToList();
        var planIds = plans.Select(p => p.StudyPlanId).Distinct().ToList();
        var courses = await context.StudyPlanCourses
            .Where(c => term != null && planIds.Contains(c.StudyPlanId) && c.IsRequired && c.RecommendedTerm == term)
            .Select(c => new
            {
                c.StudyPlanId,
                c.RecommendedLevel,
                Course = new CourseName(c.CourseId, c.Course.CourseCode, c.Course.TitleAr),
            })
            .ToListAsync(cancellationToken);

        var courseIds = courses.Select(c => c.Course.CourseId).Distinct().ToList();
        var prerequisites = (await (
            from link in context.CoursePrerequisites
            where courseIds.Contains(link.CourseId)
            join start in context.Semesters on link.EffectiveFromSemesterId equals start.SemesterId
            where start.StartDate <= semester.StartDate
            where link.EffectiveToSemesterId == null || context.Semesters
                .Any(end => end.SemesterId == link.EffectiveToSemesterId && end.StartDate >= semester.StartDate)
            orderby link.PrerequisiteCourse.CourseCode
            select new
            {
                link.CourseId,
                Needs = new CourseName(
                    link.PrerequisiteCourseId, link.PrerequisiteCourse.CourseCode, link.PrerequisiteCourse.TitleAr),
            }).ToListAsync(cancellationToken)).ToLookup(p => p.CourseId, p => p.Needs);

        var byPlan = courses.ToLookup(c => c.StudyPlanId, c => (
            c.RecommendedLevel, new PlannedCourse(c.Course, [.. prerequisites[c.Course.CourseId]])));
        return plans.SelectMany(p => byPlan[p.StudyPlanId], (p, course) => (p.StudentId, course))
            .ToLookup(p => p.StudentId, p => p.course);
    }

    /// <summary>What students may see. A row for one program wins over the row for all programs.</summary>
    private sealed class PublishedResults(Dictionary<(int Semester, ResultType Type, int? Program), bool> rows)
    {
        public static async Task<PublishedResults> LoadAsync(AppDbContext context, CancellationToken cancellationToken) =>
            new(await context.GradePublications
                .ToDictionaryAsync(p => (p.SemesterId, p.ResultType, p.ProgramId), p => p.IsPublished, cancellationToken));

        public bool Has(int semesterId, ResultType type, int? programId) =>
            rows.TryGetValue((semesterId, type, programId), out var own)
                ? own
                : rows.GetValueOrDefault((semesterId, type, null));
    }
}
