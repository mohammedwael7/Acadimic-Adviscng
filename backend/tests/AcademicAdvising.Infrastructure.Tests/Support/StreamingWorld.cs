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
/// One academic year with a closed summer, the next first semester, a Mathematics division plan of 9 courses of
/// 3 hours and a university course, and students who passed some of them.
/// </summary>
internal sealed class StreamingWorld(AppDbContext db)
{
    // Programs of the seed. The first three are open to Mathematics, Zoology only to Science.
    public const int Mathematics = 1, Computing = 2, Statistics = 3, Zoology = 19;

    private const int College = 2, University = 1;
    private static readonly DateTime Now = new(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc);
    private static int _sequence;

    private readonly List<CourseOffering> _offerings = [];
    private int _divisionPlanId;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public Semester Summer { get; private set; } = null!;

    public Semester Next { get; private set; } = null!;

    /// <summary>The position of the university course. The positions before it are Level 1 courses.</summary>
    public static int UniversityCourse => 9;

    /// <param name="startYear">The first calendar year of the academic year.</param>
    /// <param name="closed">Whether the summer has ended.</param>
    /// <param name="plansFor">The programs with an active study plan.</param>
    public async Task<StreamingWorld> BuildAsync(int startYear = 2025, bool closed = true, params int[] plansFor)
    {
        Summer = await SaveAsync(new Semester(
            $"{startYear}/{startYear + 1}", Term.Summer, new(startYear + 1, 7, 4), new(startYear + 1, 8, 27)));
        Next = await SaveAsync(new Semester(
            $"{startYear + 1}/{startYear + 2}", Term.First, new(startYear + 1, 9, 19), new(startYear + 2, 1, 14)));
        Summer.Start();
        if (closed)
        {
            Summer.Close();
        }

        var plan = StudyPlan.ForDivision(1, "خطة الشعبة", (short)Number(), Summer.SemesterId, 30);
        for (var i = 0; i <= UniversityCourse; i++)
        {
            var course = await SaveAsync(new Course(
                $"ش {Number()}", "مقرر", 3, CourseScope.Department, courseLevel: 1, departmentId: 1, lectureHours: 3));
            plan.AddRequiredCourse(course.CourseId, i == UniversityCourse ? University : College, 3, 1, 1);
            _offerings.Add(await SaveAsync(new CourseOffering(course.CourseId, Summer.SemesterId)));
        }

        plan.Activate();
        _divisionPlanId = (await SaveAsync(plan)).StudyPlanId;
        foreach (var programId in plansFor)
        {
            var program = StudyPlan.ForProgram(
                programId, "خطة البرنامج", (short)Number(), Summer.SemesterId, 108);
            program.Activate();
            await SaveAsync(program);
        }

        return this;
    }

    public Task CapacityAsync(int programId, int seats) => SaveAsync(new AcademicRule(
        AcademicRuleCodes.StreamingCapacity, RuleValueType.Int, $"{seats}", false, "OWNER", programId));

    /// <param name="cgpa">Null means that no summary was calculated.</param>
    /// <param name="passed">How many Level 1 courses the student passed.</param>
    /// <param name="choices">The programs, the most wanted first.</param>
    public async Task<Student> StudentAsync(decimal? cgpa, int passed = 8, params int[] choices)
    {
        var number = Number();
        var student = await SaveAsync(new Student(
            User.CreateStudent($"streaming{number}@test.edu", "hash", $"طالب {number:0000}", Now),
            $"{29700000000000 + number}", $"S-{number}", divisionId: 1, Summer.SemesterId));
        await JoinAsync(student, cgpa, passed, choices);
        return student;
    }

    /// <summary>Gives a saved student the division plan, the results and the choices.</summary>
    public async Task JoinAsync(Student student, decimal? cgpa, int passed, params int[] choices)
    {
        await SaveAsync(new StudentStudyPlan(student.StudentId, _divisionPlanId, Summer.StartDate));
        for (var i = 0; i < passed; i++)
        {
            await PassAsync(student, i);
        }

        if (cgpa is not null)
        {
            await SaveAsync(new StudentSemesterSummary(student.StudentId, Summer.SemesterId,
                new(cgpa, cgpa, 24, 24, 24, 24, 2, StandingCode.Good), Now));
        }

        foreach (var (index, programId) in choices.Index())
        {
            await SaveAsync(new StudentProgramChoice(
                student.StudentId, programId, (byte)(index + 1), Summer.SemesterId));
        }
    }

    public async Task PassAsync(Student student, int course)
    {
        var enrollment = Enrollment.Register(student.StudentId, _offerings[course], 3, 1, student.UserId);
        enrollment.Complete(
            await db.GradeScales.SingleAsync(g => g.GradeLetter == "ب", Token), 3m, null, null, null, Now);
        await SaveAsync(enrollment);
    }

    public async Task<T> SaveAsync<T>(T entity) where T : class
    {
        db.Add(entity);
        await db.SaveChangesAsync(Token);
        return entity;
    }

    private static int Number() => Interlocked.Increment(ref _sequence);
}
