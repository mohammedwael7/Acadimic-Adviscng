using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The catalog that every signed-in user can read (FR-PLAN-06).</summary>
[Trait("Task", "T07.4")]
[Trait("Gate", "T07")]
public sealed class CatalogTests(SqlServerFixture sql) : RecordTest(sql)
{
    private async Task<string> ReaderAsync() => await TokenOfAsync(await StudentAsync());

    private static string Unique() => $"عنوان{Guid.NewGuid():N}";

    [Fact]
    public async Task The_reference_lists_come_from_the_regulations()
    {
        var token = await ReaderAsync();

        Assert.Equal(6, (await GetAsync("departments", token)).GetArrayLength());
        Assert.Equal(["MATH", "SCI"], (await GetAsync("divisions", token)).EnumerateArray().Select(d => d.Text("code")));
        var programs = (await GetAsync("programs", token)).EnumerateArray().ToList();
        Assert.Equal(28, programs.Count);
        Assert.Equal(("س", "Single", "ر"), (programs[1].Text("code"), programs[1].Text("type"),
            programs[1].GetProperty("department").Text("code")));
    }

    [Fact]
    public async Task Programs_can_be_limited_to_a_division()
    {
        var codes = (await GetAsync("programs?divisionId=1", await ReaderAsync())).EnumerateArray()
            .Select(p => p.Text("code")).ToList();

        Assert.Contains("س", codes);
        Assert.DoesNotContain("ح", codes);
    }

    [Fact]
    public async Task Search_finds_a_course_by_title_and_by_code_with_or_without_the_space()
    {
        var title = Unique();
        var course = await CourseAsync(title: title);
        var token = await ReaderAsync();

        foreach (var text in new[] { title, course.CourseCode, course.CourseCode.Replace(" ", "") })
        {
            var found = await GetAsync($"courses?pageSize=100&search={Uri.EscapeDataString(text)}", token);
            Assert.Contains(course.CourseId, found.List("items").Select(c => c.Int("courseId")));
        }

        // A wildcard is only a character.
        Assert.Empty((await GetAsync("courses?search=%25", token)).List("items"));
    }

    [Fact]
    public async Task The_list_comes_in_pages_and_leaves_out_courses_that_ended()
    {
        var title = Unique();
        var courses = new List<Course>();
        for (var i = 0; i < 4; i++)
        {
            courses.Add(await CourseAsync(title: title));
        }

        await DbAsync(async db =>
        {
            (await db.Courses.SingleAsync(c => c.CourseId == courses[3].CourseId, Token)).Deactivate();
            return await db.SaveChangesAsync(Token);
        });
        var token = await ReaderAsync();
        var search = $"courses?search={title}&level=1&departmentId=1&pageSize=2";

        var (first, second) = (await GetAsync(search, token), await GetAsync($"{search}&page=2", token));

        Assert.Equal((1, 2, 3), (first.Int("page"), first.Int("pageSize"), first.Int("totalCount")));
        Assert.Equal(courses.Take(3).Select(c => c.CourseId).Order(),
            first.List("items").Concat(second.List("items")).Select(c => c.Int("courseId")).Order());
        Assert.Empty((await GetAsync($"courses?search={title}&level=2", token)).List("items"));
        Assert.Empty((await GetAsync($"courses?search={title}&departmentId=2", token)).List("items"));
        Assert.Equal((1, 20), Paging(await GetAsync("courses", token)));

        static (int, int) Paging(System.Text.Json.JsonElement page) => (page.Int("page"), page.Int("pageSize"));
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("page=2147483647", "page")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("level=5", "level")]
    public async Task A_wrong_filter_is_refused(string query, string field)
    {
        var problem = await RefusedAsync(
            SendAsync(HttpMethod.Get, $"courses?{query}", await ReaderAsync()), 400, "INVALID_REQUEST");

        Assert.Equal([field], problem.List("errors").Select(e => e.Text("field")));
    }

    [Fact]
    public async Task A_course_shows_its_details_and_the_prerequisites_in_force()
    {
        var semester = await SemesterAsync();
        var (course, needed, ended) = (await CourseAsync(), await CourseAsync(), await CourseAsync());
        var coordinator = await AdvisorAsync();
        await DbAsync(async db =>
        {
            (await db.Courses.SingleAsync(c => c.CourseId == course.CourseId, Token))
                .Describe("وصف", "مخرجات", coordinator.AdvisorId);
            db.Add(new CoursePrerequisite(course.CourseId, needed.CourseId, semester.SemesterId));
            var old = new CoursePrerequisite(course.CourseId, ended.CourseId, semester.SemesterId);
            old.End(semester.SemesterId);
            db.Add(old);
            return await db.SaveChangesAsync(Token);
        });
        var token = await ReaderAsync();

        var details = await GetAsync($"courses/{course.CourseId}", token);
        var prerequisites = await GetAsync($"courses/{course.CourseId}/prerequisites", token);

        Assert.Equal((course.CourseCode, 3, 2, 2, "Department"), (details.Text("courseCode"),
            details.Int("creditHours"), details.Int("lectureHours"), details.Int("practicalHours"), details.Text("scope")));
        Assert.Equal(("وصف", "مخرجات", "مرشد"),
            (details.Text("descriptionAr"), details.Text("learningOutcomes"), details.Text("coordinatorName")));
        Assert.True(details.IsNull("studyPlanId"));
        Assert.Equal([[needed.CourseId]], details.PrerequisiteIds());
        Assert.Equal([[needed.CourseId]], prerequisites.PrerequisiteIds());
    }

    [Fact]
    public async Task A_course_has_the_hours_and_prerequisites_of_the_plan_of_the_student()
    {
        var semester = await SemesterAsync();
        var (course, needed, either, or, ofDepartment) = (await CourseAsync(creditHours: 3), await CourseAsync(),
            await CourseAsync(), await CourseAsync(), await CourseAsync());
        await AddAsync(new CoursePrerequisite(course.CourseId, ofDepartment.CourseId, semester.SemesterId));
        var plan = await ProgramPlanAsync(semester, p =>
        {
            p.AddRequiredCourse(course.CourseId, Major, 2, 2, 1);
            p.AddPrerequisite(course.CourseId, [needed.CourseId]);
            p.AddPrerequisite(course.CourseId, [either.CourseId, or.CourseId]);
            p.NoteUnknownPrerequisites(course.CourseId, "ك 999");
        });
        var (student, other) = (await StudentAsync(), await StudentAsync());
        await FollowAsync(student, plan);
        var (own, advisor) = (await TokenOfAsync(student), await AdvisorTokenOfAsync(student));
        var path = $"courses/{course.CourseId}";

        foreach (var answer in new[]
        {
            await GetAsync(path, own),
            await GetAsync($"{path}/prerequisites", own),
            await GetAsync($"{path}?student=me", own),
            await GetAsync($"{path}?student={student.StudentId}", advisor),
            await GetAsync($"{path}/prerequisites?student={student.StudentId}", advisor),
        })
        {
            Assert.Equal(plan.StudyPlanId, answer.Int("studyPlanId"));
            Assert.Equal([[needed.CourseId], [either.CourseId, or.CourseId]], answer.PrerequisiteIds());
            Assert.Equal("ك 999", answer.Text("unknownPrerequisites"));
        }

        Assert.Equal(2, (await GetAsync(path, own)).Int("creditHours"));
        Assert.Equal(2, (await GetAsync($"{path}?student={student.StudentId}", advisor)).Int("creditHours"));

        // Without a student, or for one whose plan does not have the course, only the department's table is left.
        foreach (var token in new[] { advisor, await TokenOfAsync(other) })
        {
            var catalog = await GetAsync(path, token);
            Assert.True(catalog.IsNull("studyPlanId"));
            Assert.Equal(3, catalog.Int("creditHours"));
            Assert.Equal([[ofDepartment.CourseId]], catalog.PrerequisiteIds());
        }
    }

    [Fact]
    public async Task After_streaming_the_program_plan_decides_and_the_division_plan_still_answers_for_its_courses()
    {
        var semester = await SemesterAsync();
        var (both, first) = (await CourseAsync(creditHours: 4), await CourseAsync(creditHours: 4));
        var student = await StudentAsync();
        await FollowAsync(student, await ProgramPlanAsync(
            semester, p => p.AddRequiredCourse(both.CourseId, Major, 2, 2, 1)));
        await FollowAsync(student, await DivisionPlanAsync(semester, p =>
        {
            p.AddRequiredCourse(both.CourseId, College, 3, 1, 1);
            p.AddRequiredCourse(first.CourseId, College, 3, 1, 1);
        }), ended: true);
        var token = await TokenOfAsync(student);

        Assert.Equal(2, (await GetAsync($"courses/{both.CourseId}", token)).Int("creditHours"));
        Assert.Equal(3, (await GetAsync($"courses/{first.CourseId}", token)).Int("creditHours"));
    }

    [Theory]
    [Trait("Gate", "T07")]
    [InlineData("")]
    [InlineData("/prerequisites")]
    public async Task The_course_page_does_not_open_the_plan_of_somebody_else(string route)
    {
        var (course, student) = (await CourseAsync(), await StudentAsync());
        var stranger = await AdvisorTokenOfAsync(await StudentAsync());

        foreach (var token in new[] { stranger, await ReaderAsync() })
        {
            await RefusedAsync(SendAsync(HttpMethod.Get,
                $"courses/{course.CourseId}{route}?student={student.StudentId}", token), 404, "NOT_FOUND");
        }
    }

    [Fact]
    public async Task Two_courses_with_one_code_are_both_found_and_stay_on_their_pages()
    {
        var code = $"T {Next()}";
        var title = Unique();
        var courses = new List<int>();
        foreach (var variant in new[] { null, "ب", "ج" })
        {
            courses.Add((await AddAsync(new Course(
                code, title, 3, CourseScope.Department, 1, 1, codeVariant: variant))).CourseId);
        }

        var token = await ReaderAsync();
        var found = new List<System.Text.Json.JsonElement>();
        for (var page = 1; page <= 3; page++)
        {
            found.AddRange((await GetAsync($"courses?search={title}&pageSize=1&page={page}", token)).List("items"));
        }

        Assert.Equal(courses, found.Select(c => c.Int("courseId")));
        Assert.All(found, c => Assert.Equal(code, c.Text("courseCode")));
    }

    [Theory]
    [InlineData("courses/0")]
    [InlineData("courses/0/prerequisites")]
    [InlineData("study-plans/0")]
    public async Task What_does_not_exist_is_not_found(string path) =>
        await RefusedAsync(SendAsync(HttpMethod.Get, path, await ReaderAsync()), 404, "NOT_FOUND");

    [Fact]
    public async Task Offerings_are_those_of_the_semester_that_are_still_active()
    {
        var (semester, other) = (await SemesterAsync(), await SemesterAsync());
        var (offered, cancelled) = (await CourseAsync(), await CourseAsync());
        await AddAsync(new CourseOffering(offered.CourseId, semester.SemesterId, 60, instructorName: "د. تجريبي"));
        await OfferingAsync(offered, other);
        var inactive = new CourseOffering(cancelled.CourseId, semester.SemesterId);
        inactive.Deactivate();
        await AddAsync(inactive);
        var token = await ReaderAsync();

        var offering = (await GetAsync($"courses/offerings?semesterId={semester.SemesterId}", token))
            .EnumerateArray().Single();

        Assert.Equal((offered.CourseId, 60, "د. تجريبي"),
            (offering.GetProperty("course").Int("courseId"), offering.Int("capacity"), offering.Text("instructorName")));
        await RefusedAsync(SendAsync(HttpMethod.Get, "courses/offerings", token), 400, "INVALID_REQUEST");
    }

    [Fact]
    public async Task A_study_plan_is_readable_once_it_is_active()
    {
        var semester = await SemesterAsync();
        var course = await CourseAsync();
        var plan = await ProgramPlanAsync(semester, p => p.AddRequiredCourse(course.CourseId, Major, 2, 2, 1));
        var draft = await AddAsync(StudyPlan.ForProgram(2, "مسودة", (short)Next(), semester.SemesterId, 108));
        var token = await ReaderAsync();

        var found = await GetAsync($"study-plans/{plan.StudyPlanId}", token);

        Assert.Equal((plan.PlanName, 108), (found.Text("name"), found.Int("totalCredits")));
        Assert.Equal([(course.CourseId, 2)],
            found.List("courses").Select(c => (c.Int("courseId"), c.Int("creditHours"))));
        await RefusedAsync(SendAsync(HttpMethod.Get, $"study-plans/{draft.StudyPlanId}", token), 404, "NOT_FOUND");
    }
}
