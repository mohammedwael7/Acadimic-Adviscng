using System.Net.Http.Json;
using System.Text.Json;
using AcademicAdvising.Application.AcademicRecords;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests.Support;

/// <summary>
/// Builds academic records. Every semester gets its own year, so publishing it cannot show or hide the results
/// of another test. The years are long past, so none of them is taken for the current semester.
/// </summary>
public abstract class RecordTest(SqlServerFixture sql) : AuthTest(sql)
{
    protected const int University = 1, College = 2, Major = 3;

    /// <summary>What an Admin publishes at the end of a semester.</summary>
    protected static readonly ResultType[] Everything =
        [ResultType.Final, ResultType.SemesterGpa, ResultType.CumulativeGpa];

    private static int _year = 1000;

    protected static readonly DateOnly Today = new(2026, 9, 20);

    private DateTime Now => Clock.GetUtcNow().UtcDateTime;

    protected Task<T> AddAsync<T>(T entity) where T : class => DbAsync(async db =>
    {
        db.Add(entity);
        await db.SaveChangesAsync(Token);
        return entity;
    });

    /// <summary>Each call gives a later semester than the one before.</summary>
    protected Task<Semester> SemesterAsync()
    {
        var year = Interlocked.Increment(ref _year);
        return AddAsync(new Semester($"{year}/{year + 1}", Term.First, new(year, 9, 20), new(year + 1, 1, 14)));
    }

    protected Task<Course> CourseAsync(byte creditHours = 3, string? title = null) => AddAsync(new Course(
        $"T {Next()}", title ?? "مقرر", creditHours, CourseScope.Department, 1, 1, lectureHours: 2, practicalHours: 2));

    protected Task<CourseOffering> OfferingAsync(Course course, Semester semester) =>
        AddAsync(new CourseOffering(course.CourseId, semester.SemesterId));

    protected async Task<Enrollment> EnrollAsync(Student student, Semester semester, Course course, byte attemptNo = 1)
    {
        var offering = await DbAsync(db => db.CourseOfferings.SingleOrDefaultAsync(
            o => o.CourseId == course.CourseId && o.SemesterId == semester.SemesterId, Token))
            ?? await OfferingAsync(course, semester);
        return await AddAsync(
            Enrollment.Register(student.StudentId, offering, course.CreditHours, attemptNo, student.UserId));
    }

    /// <summary>Records a result. It stays hidden until <see cref="PublishAsync"/>.</summary>
    protected async Task ResultAsync(
        Student student, Semester semester, Course course, string letter = "ب", decimal points = 3m,
        byte attemptNo = 1)
    {
        var id = (await EnrollAsync(student, semester, course, attemptNo)).EnrollmentId;
        await DbAsync(async db =>
        {
            var enrollment = await db.Enrollments.SingleAsync(e => e.EnrollmentId == id, Token);
            var grade = await db.GradeScales.SingleAsync(g => g.GradeLetter == letter, Token);
            if (letter == GradeScale.Deprived)
            {
                enrollment.Deprive(grade, Now);
            }
            else
            {
                enrollment.Complete(grade, points, (points * 10) + 50, 40, null, Now);
            }

            return await db.SaveChangesAsync(Token);
        });
    }

    protected Task PublishAsync(Semester semester, params ResultType[] types) => PublishAsync(semester, null, types);

    protected Task PublishAsync(Semester semester, int? programId, params ResultType[] types) => DbAsync(async db =>
    {
        foreach (var type in types)
        {
            var publication = new GradePublication(semester.SemesterId, type, programId);
            publication.Publish(await db.Users.Select(u => u.UserId).FirstAsync(Token), Now);
            db.Add(publication);
        }

        return await db.SaveChangesAsync(Token);
    });

    /// <summary>Closes the semesters and lets the real calculation write the official figures.</summary>
    protected async Task CloseAsync(Student student, params Semester[] semesters)
    {
        await DbAsync(async db =>
        {
            var ids = semesters.Select(s => s.SemesterId).ToList();
            foreach (var semester in await db.Semesters.Where(s => ids.Contains(s.SemesterId)).ToListAsync(Token))
            {
                semester.Start();
                semester.Close();
            }

            return await db.SaveChangesAsync(Token);
        });
        await using var scope = Host.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider
            .GetRequiredService<ICommandHandler<RecalculateStudentSummaries, RecalculatedSummaries>>()
            .HandleAsync(new(student.StudentId), Token);
        Assert.True(result.IsSuccess);
    }

    protected async Task<StudyPlan> DivisionPlanAsync(Semester semester, Action<StudyPlan> fill) => await PlanAsync(
        StudyPlan.ForDivision(1, "خطة الشعبة", (short)Next(), semester.SemesterId, 38, "لائحة 2015"), fill);

    protected async Task<StudyPlan> ProgramPlanAsync(Semester semester, Action<StudyPlan> fill) => await PlanAsync(
        StudyPlan.ForProgram(2, "خطة علوم الحاسب", (short)Next(), semester.SemesterId, 108, "لائحة 2015"), fill);

    protected Task FollowAsync(Student student, StudyPlan plan, bool ended = false)
    {
        var following = new StudentStudyPlan(student.StudentId, plan.StudyPlanId, ended ? Today.AddYears(-1) : Today);
        if (ended)
        {
            following.End(Today);
        }

        return AddAsync(following);
    }

    protected Task StreamAsync(Student student, int programId) => DbAsync(async db =>
    {
        (await db.Students.SingleAsync(s => s.StudentId == student.StudentId, Token)).AssignProgram(programId);
        return await db.SaveChangesAsync(Token);
    });

    protected async Task<string> TokenOfAsync(Student student) => (await SessionAsync(LoginAsync(student))).AccessToken;

    /// <summary>Gives the student an advisor and signs the advisor in.</summary>
    protected async Task<string> AdvisorTokenOfAsync(Student student)
    {
        var advisor = await AdvisorAsync();
        await AssignAsync(student, advisor);
        return (await SessionAsync(LoginAsync(advisor.User))).AccessToken;
    }

    protected async Task<JsonElement> GetAsync(string path, string accessToken)
    {
        var response = await SendAsync(HttpMethod.Get, path, accessToken);
        Assert.True(response.IsSuccessStatusCode, $"{path}: {await response.Content.ReadAsStringAsync(Token)}");
        return await response.Content.ReadFromJsonAsync<JsonElement>(Token);
    }

    private Task<StudyPlan> PlanAsync(StudyPlan plan, Action<StudyPlan> fill)
    {
        fill(plan);
        plan.Activate();
        return AddAsync(plan);
    }
}

internal static class JsonExtensions
{
    public static string? Text(this JsonElement json, string name) => json.GetProperty(name).GetString();

    public static int Int(this JsonElement json, string name) => json.GetProperty(name).GetInt32();

    public static decimal Decimal(this JsonElement json, string name) => json.GetProperty(name).GetDecimal();

    public static bool IsNull(this JsonElement json, string name) =>
        json.GetProperty(name).ValueKind == JsonValueKind.Null;

    public static List<JsonElement> List(this JsonElement json, string name) =>
        [.. json.GetProperty(name).EnumerateArray()];

    /// <summary>The ids of the prerequisites: one list for each group of alternatives.</summary>
    public static List<List<int>> PrerequisiteIds(this JsonElement json) =>
        [.. json.List("prerequisites").Select(g => g.List("oneOf").Select(c => c.Int("courseId")).Order().ToList())];
}
