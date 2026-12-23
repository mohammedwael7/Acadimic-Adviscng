using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests.Support;

/// <summary>
/// A semester in its first week with an open period, and a Level 1 plan: seven courses of 3 hours (the last one
/// is of Level 2) and a choice of two out of three courses of 2 hours. All are offered without a limit.
/// </summary>
public sealed class RegistrationScenario
{
    private const int CollegeCategory = 2;
    private const int UniversityCategory = 1;

    private static int _planVersion = 1000;

    private readonly AppDbContext _db;
    private readonly DateTime _now;

    private RegistrationScenario(AppDbContext db, DateTime now) => (_db, _now) = (db, now);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public Semester Semester { get; private set; } = null!;
    public RegistrationPeriod Period { get; private set; } = null!;
    public StudyPlan Plan { get; private set; } = null!;

    /// <summary>Six courses of Level 1.</summary>
    public IReadOnlyList<Course> Courses { get; private set; } = [];

    public Course HigherCourse { get; private set; } = null!;

    /// <summary>Two of these three are enough.</summary>
    public IReadOnlyList<Course> Choices { get; private set; } = [];

    /// <summary>Fifteen hours, which is a load that every student may take.</summary>
    public int[] FifteenHours => [.. Courses.Take(5).Select(c => c.CourseId)];

    public static async Task<RegistrationScenario> CreateAsync(
        AppDbContext db, DateTime now, Term term = Term.First, PeriodType period = PeriodType.Regular)
    {
        var scenario = new RegistrationScenario(db, now);
        await scenario.BuildAsync(term, period);
        return scenario;
    }

    /// <summary>The same scenario on another connection.</summary>
    public RegistrationScenario On(AppDbContext db) => new(db, _now)
    {
        Semester = Semester,
        Period = Period,
        Plan = Plan,
        Courses = Courses,
        HigherCourse = HigherCourse,
        Choices = Choices,
    };

    public async Task ClosePeriodAsync()
    {
        (await _db.RegistrationPeriods.SingleAsync(p => p.PeriodId == Period.PeriodId, Token)).Close(null);
        await _db.SaveChangesAsync(Token);
    }

    /// <summary>Opens another period of the same semester and closes the first one.</summary>
    public async Task MoveToPeriodAsync(PeriodType type)
    {
        await ClosePeriodAsync();
        Period = NewPeriod(type);
        await SaveAsync(Period);
    }

    /// <summary>Gives a student the plan, and an advisor when there is one.</summary>
    public async Task JoinAsync(Student student, Advisor? advisor)
    {
        await SaveAsync(new StudentStudyPlan(student.StudentId, Plan.StudyPlanId, Semester.StartDate));
        if (advisor is not null)
        {
            await SaveAsync(new AdvisorAssignment(
                student.StudentId, advisor.AdvisorId, Semester.StartDate, advisor.UserId));
        }
    }

    /// <summary>Changes the offering of a course in the semester.</summary>
    public async Task OfferAsync(Course course, int? capacity = null, bool onlyForRetake = false, bool active = true)
    {
        var offering = await _db.CourseOfferings.SingleAsync(
            o => o.CourseId == course.CourseId && o.SemesterId == Semester.SemesterId, Token);
        offering.Change(capacity, null, onlyForRetake, null);
        if (!active)
        {
            offering.Deactivate();
        }

        await _db.SaveChangesAsync(Token);
    }

    /// <summary>The plan requires one of these courses.</summary>
    public Task RequireAsync(Course course, params Course[] oneOf) =>
        ChangePlanAsync(plan => plan.AddPrerequisite(course.CourseId, [.. oneOf.Select(c => c.CourseId)]));

    public async Task ChangePlanAsync(Action<StudyPlan> change)
    {
        change(await _db.StudyPlans.Include(p => p.Courses).ThenInclude(c => c.Prerequisites)
            .SingleAsync(p => p.StudyPlanId == Plan.StudyPlanId, Token));
        await _db.SaveChangesAsync(Token);
    }

    /// <summary>An offered course that is in no plan.</summary>
    public async Task<Course> AddOutsideCourseAsync()
    {
        var course = NewCourse(1);
        await SaveAsync(course);
        await SaveAsync(new CourseOffering(course.CourseId, Semester.SemesterId));
        return course;
    }

    /// <summary>Puts the student directly in a course of the semester.</summary>
    public async Task<Enrollment> RegisterAsync(Student student, Course course)
    {
        var offering = await _db.CourseOfferings.SingleAsync(
            o => o.CourseId == course.CourseId && o.SemesterId == Semester.SemesterId, Token);
        var enrollment = Enrollment.Register(student.StudentId, offering, course.CreditHours, 1, student.UserId);
        await SaveAsync(enrollment);
        return enrollment;
    }

    /// <summary>Adds a closed earlier semester with one result, and its summary when there is an average.</summary>
    public async Task<Semester> AddPastResultAsync(
        Student student, Course course, bool passed, decimal? cgpa = null, StandingCode standing = StandingCode.Good)
    {
        var past = new Semester(Semester.AcademicYear, Term.Second, Semester.StartDate.AddDays(-200),
            Semester.StartDate.AddDays(-100));
        await SaveAsync(past);
        var offering = new CourseOffering(course.CourseId, past.SemesterId);
        await SaveAsync(offering);
        var enrollment = Enrollment.Register(student.StudentId, offering, course.CreditHours, 1, student.UserId);
        var letter = passed ? "ب" : GradeScale.Failed;
        enrollment.Complete(await _db.GradeScales.SingleAsync(g => g.GradeLetter == letter, Token),
            passed ? 3m : 0m, null, null, null, _now);
        await SaveAsync(enrollment);
        past.Start();
        past.Close();
        if (cgpa is not null)
        {
            _db.Add(new StudentSemesterSummary(student.StudentId, past.SemesterId,
                new(cgpa, cgpa, 3, 0, 3, 0, 1, standing), _now));
        }

        await _db.SaveChangesAsync(Token);
        return past;
    }

    private async Task BuildAsync(Term term, PeriodType period)
    {
        var today = DateOnly.FromDateTime(_now);
        Semester = new Semester($"{today.Year}/{today.Year + 1}", term, today.AddDays(-2), today.AddDays(100));
        await SaveAsync(Semester);
        Period = NewPeriod(period);
        await SaveAsync(Period);

        Courses = [.. Enumerable.Range(0, 6).Select(_ => NewCourse(1))];
        HigherCourse = NewCourse(2);
        Choices =
        [
            .. Enumerable.Range(0, 3).Select(_ => new Course(
                Code(), "مقرر جامعة", 2, CourseScope.University, courseLevel: 1, departmentId: null)),
        ];
        Course[] all = [.. Courses, HigherCourse, .. Choices];
        _db.AddRange(all.Cast<object>());
        await _db.SaveChangesAsync(Token);
        _db.AddRange(all.Select(c => (object)new CourseOffering(c.CourseId, Semester.SemesterId)));

        Plan = StudyPlan.ForDivision(
            1, "خطة", (short)Interlocked.Increment(ref _planVersion), Semester.SemesterId, 30);
        foreach (var course in Courses)
        {
            Plan.AddRequiredCourse(course.CourseId, CollegeCategory, course.CreditHours, 1, 1);
        }

        Plan.AddRequiredCourse(HigherCourse.CourseId, CollegeCategory, HigherCourse.CreditHours, 2, 1);
        var group = Plan.AddElectiveGroup("اختياري جامعة", 4, 2);
        foreach (var course in Choices)
        {
            Plan.AddElectiveCourse(course.CourseId, UniversityCategory, group, course.CreditHours, null, null);
        }

        await SaveAsync(Plan);
    }

    private RegistrationPeriod NewPeriod(PeriodType type)
    {
        var period = new RegistrationPeriod(Semester.SemesterId, type, _now.AddDays(-1), _now.AddDays(5));
        period.Open(null);
        return period;
    }

    private static Course NewCourse(byte level) =>
        new(Code(), "مقرر", 3, CourseScope.Department, level, departmentId: 1, lectureHours: 3);

    private static string Code() => $"T{Guid.NewGuid():N}"[..20];

    private async Task SaveAsync(object entity)
    {
        _db.Add(entity);
        await _db.SaveChangesAsync(Token);
    }
}
