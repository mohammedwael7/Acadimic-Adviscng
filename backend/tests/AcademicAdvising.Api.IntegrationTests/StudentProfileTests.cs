using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The academic file with the progress towards graduation (FR-PROF-02 to 05).</summary>
[Trait("Task", "T07.1")]
[Trait("Gate", "T07")]
public sealed class StudentProfileTests(SqlServerFixture sql) : RecordTest(sql)
{
    [Fact]
    public async Task A_level_1_student_has_a_division_and_no_program()
    {
        var student = await StudentAsync();

        var profile = await GetAsync("students/me/profile", await TokenOfAsync(student));

        Assert.Equal(student.StudentId, profile.Int("studentId"));
        Assert.Equal(student.User.FullNameAr, profile.Text("fullNameAr"));
        Assert.Equal(student.StudentNumber, profile.Text("studentNumber"));
        Assert.Equal(student.NationalId, profile.Text("nationalId"));
        Assert.Equal("MATH", profile.GetProperty("division").Text("code"));
        Assert.Equal((1, "Active"), (profile.Int("academicLevel"), profile.Text("status")));
        Assert.All(["program", "department", "advisor", "cumulativeGpa", "standing"],
            field => Assert.True(profile.IsNull(field), field));
        Assert.Equal((0, 146), (profile.GetProperty("progress").Int("totalEarned"),
            profile.GetProperty("progress").Int("totalRequired")));
    }

    [Fact]
    public async Task After_streaming_the_program_and_its_department_appear()
    {
        var student = await StudentAsync();
        await StreamAsync(student, programId: 2);

        var profile = await GetAsync("students/me/profile", await TokenOfAsync(student));

        Assert.Equal("علوم حاسب", profile.GetProperty("program").Text("nameAr"));
        Assert.Equal("ر", profile.GetProperty("department").Text("code"));
        Assert.Equal("MATH", profile.GetProperty("division").Text("code"));
    }

    [Fact]
    public async Task The_advisor_does_not_get_the_national_id_because_it_opens_the_students_account()
    {
        var student = await StudentAsync();

        var profile = await GetAsync($"students/{student.StudentId}/profile", await AdvisorTokenOfAsync(student));

        Assert.True(profile.IsNull("nationalId"));
        Assert.Equal("مرشد", profile.GetProperty("advisor").Text("fullNameAr"));
    }

    [Fact]
    public async Task The_figures_are_those_of_the_last_semester_whose_cumulative_gpa_is_published()
    {
        var student = await StudentAsync();
        var (first, second) = (await SemesterAsync(), await SemesterAsync());
        await ResultAsync(student, first, await CourseAsync(), points: 3m);
        await ResultAsync(student, second, await CourseAsync(), "ر", 0m);
        await CloseAsync(student, first, second);
        await PublishAsync(first, Everything);
        await PublishAsync(second, ResultType.Final, ResultType.SemesterGpa);
        var token = await TokenOfAsync(student);

        var before = await GetAsync("students/me/profile", token);
        await PublishAsync(second, ResultType.CumulativeGpa);
        var after = await GetAsync("students/me/profile", token);

        Assert.Equal(3.00m, before.Decimal("cumulativeGpa"));
        Assert.Equal("Good", before.GetProperty("standing").Text("code"));
        Assert.Equal(first.SemesterId, before.GetProperty("figuresOf").Int("semesterId"));
        Assert.Equal(1.50m, after.Decimal("cumulativeGpa"));
        Assert.Equal(second.SemesterId, after.GetProperty("figuresOf").Int("semesterId"));
    }

    [Fact]
    public async Task A_bad_standing_stays_hidden_with_the_gpa_it_comes_from()
    {
        var student = await StudentAsync();
        var semester = await SemesterAsync();
        await ResultAsync(student, semester, await CourseAsync(), "ر", 0m);
        await CloseAsync(student, semester);
        await PublishAsync(semester, ResultType.Final);
        var token = await TokenOfAsync(student);

        Assert.True((await GetAsync("students/me/profile", token)).IsNull("standing"));

        await PublishAsync(semester, ResultType.CumulativeGpa);
        Assert.Equal("Warning", (await GetAsync("students/me/profile", token)).GetProperty("standing").Text("code"));
    }

    [Fact]
    public async Task Progress_counts_published_passes_of_the_plan_and_no_category_fills_another()
    {
        var student = await StudentAsync();
        var (published, hidden) = (await SemesterAsync(), await SemesterAsync());
        var (big, small, failed, unpublished, outside) = (await CourseAsync(6), await CourseAsync(2),
            await CourseAsync(), await CourseAsync(), await CourseAsync());
        await FollowAsync(student, await DivisionPlanAsync(published, plan =>
        {
            plan.AddRequiredCourse(big.CourseId, University, big.CreditHours, null, null);
            plan.AddRequiredCourse(small.CourseId, College, small.CreditHours, 1, 1);
            plan.AddRequiredCourse(failed.CourseId, College, failed.CreditHours, 1, 1);
            plan.AddRequiredCourse(unpublished.CourseId, College, unpublished.CreditHours, 1, 2);
            plan.SetRequirement(University, 4);
            plan.SetRequirement(College, 30);
        }));
        await ResultAsync(student, published, big);
        await ResultAsync(student, published, small);
        await ResultAsync(student, published, failed, "ر", 0m);
        await ResultAsync(student, published, outside);
        await ResultAsync(student, hidden, unpublished);
        await PublishAsync(published, ResultType.Final);

        var progress = await GetAsync("students/me/progress", await TokenOfAsync(student));

        // 4 of the 6 university hours count, and 2 college hours: 6 / 146.
        Assert.Equal((6, 146, 4.11m),
            (progress.Int("totalEarned"), progress.Int("totalRequired"), progress.Decimal("percent")));
        Assert.Equal([("UNIV", 6, 4), ("COLL", 2, 30)],
            progress.List("categories").Select(c => (c.Text("code")!, c.Int("earned"), c.Int("required"))));
        Assert.Equal("متطلبات الجامعة", progress.List("categories")[0].Text("nameAr"));
    }

    [Fact]
    public async Task Training_is_unknown_and_nobody_is_called_ready_to_graduate_without_the_hours()
    {
        var progress = await GetAsync("students/me/progress", await TokenOfAsync(await StudentAsync()));

        Assert.True(progress.IsNull("trainingCompleted"));
        Assert.False(progress.GetProperty("eligibleToGraduate").GetBoolean());
    }

    [Fact]
    public async Task With_all_hours_and_the_gpa_eligibility_waits_for_the_training_record()
    {
        var student = await StudentAsync();
        var semester = await SemesterAsync();
        var course = await CourseAsync(146);
        await FollowAsync(student, await DivisionPlanAsync(semester, plan =>
        {
            plan.AddRequiredCourse(course.CourseId, Major, course.CreditHours, 1, 1);
            plan.SetRequirement(Major, 146);
        }));
        await ResultAsync(student, semester, course);
        await CloseAsync(student, semester);
        await PublishAsync(semester, Everything);

        var progress = await GetAsync("students/me/progress", await TokenOfAsync(student));

        Assert.Equal(100m, progress.Decimal("percent"));
        Assert.True(progress.IsNull("eligibleToGraduate"));
    }

    [Fact]
    public async Task The_advisor_card_shows_the_office()
    {
        var student = await StudentAsync();
        var advisor = await AdvisorAsync();
        await AssignAsync(student, advisor);
        await DbAsync(async db =>
        {
            (await db.Advisors.SingleAsync(a => a.AdvisorId == advisor.AdvisorId, Token))
                .UpdateOffice("الأحد 10-12", "مكتب 5");
            return await db.SaveChangesAsync(Token);
        });

        var card = await GetAsync("students/me/advisor", await TokenOfAsync(student));

        Assert.Equal((advisor.AdvisorId, "الأحد 10-12", "مكتب 5", advisor.User.Email),
            (card.Int("advisorId"), card.Text("officeHours"), card.Text("officeLocation"), card.Text("email")));
        Assert.Equal("ر", card.GetProperty("department").Text("code"));
    }

    [Fact]
    public async Task A_student_without_an_advisor_gets_a_clear_answer() => await RefusedAsync(
        SendAsync(HttpMethod.Get, "students/me/advisor", await TokenOfAsync(await StudentAsync())),
        404, "ADVISOR_NOT_ASSIGNED");
}
