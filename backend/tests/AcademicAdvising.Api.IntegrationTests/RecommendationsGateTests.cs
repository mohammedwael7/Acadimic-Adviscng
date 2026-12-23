using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure;
using AcademicAdvising.Infrastructure.DataLoading;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The real Level 1 plans of both divisions, with the demo students in the second term.</summary>
[Trait("Gate", "T09")]
public sealed class RealPlansGateTests(SqlServerFixture sql)
{
    [Fact]
    public async Task Every_demo_student_gets_the_plan_that_fits_the_division_and_the_results()
    {
        await using var database = await sql.CreateApplicationAsync();
        await using var scope = database.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var data = Path.Combine(AppContext.BaseDirectory, "data");
        var passwords = Path.GetTempFileName();
        File.Delete(passwords);
        var report = await scope.ServiceProvider.GetRequiredService<DataImporter>().ImportAsync(
            new([Path.Combine(data, "level1"), Path.Combine(data, "demo")], "admin@demo.example.edu",
                PasswordsFile: passwords), Token);
        File.Delete(passwords);
        Assert.Empty(report.Errors);
        foreach (var semester in await db.Semesters.Where(s => s.Status == SemesterStatus.Closed).ToListAsync(Token))
        {
            var publication = new GradePublication(semester.SemesterId, ResultType.Final);
            publication.Publish((await db.Users.OrderBy(u => u.UserId).FirstAsync(Token)).UserId, DateTime.UtcNow);
            db.Add(publication);
        }

        await db.SaveChangesAsync(Token);
        using var host = new ApiHost().With(
            $"ConnectionStrings:{DependencyInjection.ConnectionStringName}", db.Database.GetConnectionString()!);
        using var client = host.Https();

        // New students of Mathematics and of Science: the second term of their own division.
        Assert.Equal(["ر 102", "ر 104", "ف 104", "ف 106", "ك 102", "ع 1", "ع 2"], await PlanAsync("DEMO-005"));
        Assert.Equal(["ج 102", "ح 102", "ف 102", "ك 102", "ن 102", "ع 1", "ع 2"], await PlanAsync("DEMO-006"));

        // A warned student: the failures that are offered first, within 14 hours.
        Assert.Equal(["ر 102", "ف 104", "ك 102", "ع 1", "ع 2"], await PlanAsync("DEMO-003"));

        // Everything of Level 1 is passed, and one of the two choices.
        Assert.Equal(["ع 2", "ع 4"], await PlanAsync("DEMO-001"));

        async Task<string[]> PlanAsync(string code)
        {
            var number = int.Parse(code[^1..]);
            using var login = await client.PostAsync("/api/v1/auth/student/login", Json(
                new { nationalId = $"2990000000000{number}", studentCode = code }), Token);
            var token = (await ReadAsync(login)).GetProperty("accessToken").GetString();
            using var request = new HttpRequestMessage(
                HttpMethod.Get, "/api/v1/students/me/recommendations/system");
            request.Headers.Authorization = new("Bearer", token);
            using var response = await client.SendAsync(request, Token);
            return [.. (await ReadAsync(response)).GetProperty("courses").EnumerateArray()
                .Select(c => c.GetProperty("courseCode").GetString()!)];
        }

        static StringContent Json(object body) =>
            new(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json");

        static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync(Token);
            Assert.True(response.IsSuccessStatusCode, content);
            return JsonDocument.Parse(content).RootElement;
        }
    }
}

/// <summary>Students of two programs who share the Level 1 plan.</summary>
[Trait("Gate", "T09")]
public sealed class ProgramsGateTests(SqlServerFixture sql) : RegistrationApiTest(sql)
{
    [Fact]
    public async Task Each_program_gets_its_own_courses()
    {
        await PrepareAsync();
        var mine = await ProgramAsync(1);
        var other = await ProgramAsync(2);

        Assert.Equal(mine.Select(c => c.CourseId), await PlanAsync(1, mine));
        Assert.Equal(other.Select(c => c.CourseId), await PlanAsync(2, other));

        async Task<IEnumerable<int>> PlanAsync(int programId, List<Course> courses)
        {
            var (student, session) = await JoinedStudentAsync();
            await DbAsync(async db =>
            {
                var past = new Semester(Scenario.Semester.AcademicYear, Term.Second,
                    Scenario.Semester.StartDate.AddDays(-200), Scenario.Semester.StartDate.AddDays(-100));
                db.Add(past);
                await db.SaveChangesAsync(Token);
                var publication = new GradePublication(past.SemesterId, ResultType.Final);
                publication.Publish(student.UserId, UtcNow);
                db.Add(publication);
                var pass = await db.GradeScales.SingleAsync(g => g.GradeLetter == "ب", Token);
                foreach (var course in (Course[])[.. Scenario.Courses, Scenario.HigherCourse, .. Scenario.Choices.Take(2)])
                {
                    var result = Domain.AcademicRecords.Enrollment.Exempt(
                        student.StudentId, course.CourseId, past.SemesterId, course.CreditHours, student.UserId);
                    result.Complete(pass, 3m, null, null, null, UtcNow);
                    db.Add(result);
                }

                var streamed = await db.Students.SingleAsync(s => s.StudentId == student.StudentId, Token);
                streamed.AssignProgram(programId);
                streamed.PromoteToNextLevel();

                // Other tests add plans of the same program at the same time, so the newest one may not be ours.
                var plan = await db.StudyPlans.SingleAsync(
                    p => p.Courses.Any(c => c.CourseId == courses[0].CourseId), Token);
                (await db.StudentStudyPlans.SingleAsync(p => p.StudentId == student.StudentId, Token))
                    .End(Scenario.Semester.StartDate);
                await db.SaveChangesAsync(Token);
                db.Add(new StudentStudyPlan(
                    student.StudentId, plan.StudyPlanId, Scenario.Semester.StartDate));
                return await db.SaveChangesAsync(Token);
            });
            return (await OkAsync(HttpMethod.Get,
                    $"students/me/recommendations/system?semesterId={SemesterId}", session))
                .GetProperty("courses").EnumerateArray().Select(c => c.GetProperty("courseId").GetInt32()).ToList();
        }
    }

    /// <summary>Two required courses of Level 2 in this term, and one that waits for Level 3.</summary>
    private Task<List<Course>> ProgramAsync(int programId) => DbAsync(async db =>
    {
        List<Course> courses = [.. new byte[] { 2, 2, 3 }.Select((level, i) => new Course(
            $"P{programId}-{i}-{Guid.NewGuid():N}"[..20], "مقرر برنامج", 3, CourseScope.Department, level,
            departmentId: 1, lectureHours: 3))];
        db.AddRange(courses);
        await db.SaveChangesAsync(Token);
        db.AddRange(courses.Select(c => new CourseOffering(c.CourseId, SemesterId)));
        var plan = StudyPlan.ForProgram(programId, "خطة برنامج", (short)(2000 + Next()), SemesterId, 108);
        foreach (var course in courses)
        {
            plan.AddRequiredCourse(course.CourseId, 3, course.CreditHours, course.CourseLevel, 1);
        }

        db.Add(plan);
        await db.SaveChangesAsync(Token);
        return courses[..2];
    });
}
