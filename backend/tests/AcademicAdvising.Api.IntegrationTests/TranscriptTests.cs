using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>Semesters, attempts and averages, as far as they are published (FR-REC-01, 02, 04 and 05).</summary>
[Trait("Task", "T07.3")]
[Trait("Gate", "T07")]
public sealed class TranscriptTests(SqlServerFixture sql) : RecordTest(sql)
{
    private async Task<JsonElement> TranscriptAsync(Student student) =>
        await GetAsync("students/me/transcript", await TokenOfAsync(student));

    [Fact]
    public async Task Published_semesters_show_every_attempt_oldest_first()
    {
        var student = await StudentAsync();
        var (first, second) = (await SemesterAsync(), await SemesterAsync());
        var (repeated, other) = (await CourseAsync(), await CourseAsync());
        await ResultAsync(student, second, repeated, attemptNo: 2);
        await ResultAsync(student, first, repeated, "ر", 0m);
        await ResultAsync(student, first, other, "أ", 4m);
        await CloseAsync(student, first, second);
        await PublishAsync(first, Everything);
        await PublishAsync(second, Everything);

        var transcript = await TranscriptAsync(student);

        var semesters = transcript.List("semesters");
        Assert.Equal([first.SemesterId, second.SemesterId], semesters.Select(s => s.Int("semesterId")));
        Assert.Equal((first.AcademicYear, "First"), (semesters[0].Text("academicYear"), semesters[0].Text("term")));
        Assert.Equal([(repeated.CourseCode, 1, "Failed", "ر", "راسب", 0m), (other.CourseCode, 1, "Passed", "أ", "ممتاز", 4m)],
            semesters[0].List("courses").Select(Row));
        Assert.Equal([(repeated.CourseCode, 2, "Passed", "ب", "جيد جداً", 3m)], semesters[1].List("courses").Select(Row));

        // First: (0 + 12) / 6. Together, one failure and the later pass: (0 + 12 + 9) / 9.
        Assert.Equal((2.00m, 2.00m), (semesters[0].Decimal("semesterGpa"), semesters[0].Decimal("cumulativeGpa")));
        Assert.Equal((3.00m, 2.33m), (semesters[1].Decimal("semesterGpa"), semesters[1].Decimal("cumulativeGpa")));
        Assert.Equal((6, 3), (semesters[0].Int("registeredCredits"), semesters[0].Int("earnedCredits")));
        Assert.Equal((2.33m, 6), (transcript.Decimal("cumulativeGpa"), transcript.Int("earnedCredits")));

        static (string?, int, string?, string?, string?, decimal) Row(JsonElement c) => (c.Text("courseCode"),
            c.Int("attemptNo"), c.Text("status"), c.Text("gradeLetter"), c.Text("gradeName"), c.Decimal("gradePoints"));
    }

    [Theory]
    [InlineData("ب", 3)]
    [InlineData(GradeScale.Failed, 0)]
    [InlineData(GradeScale.Absent, 0)]
    [InlineData(GradeScale.Deprived, 0)]
    public async Task A_result_that_is_not_published_looks_like_a_course_without_a_result(string letter, int points)
    {
        var (graded, waiting) = (await StudentAsync(), await StudentAsync());
        var semester = await SemesterAsync();
        var course = await CourseAsync();
        await ResultAsync(graded, semester, course, letter, points);
        await EnrollAsync(waiting, semester, course);

        // Publishing the midterm does not publish the final result.
        await PublishAsync(semester, ResultType.Midterm, ResultType.Coursework);

        Assert.Equal((await TranscriptAsync(waiting)).GetRawText(), (await TranscriptAsync(graded)).GetRawText());
    }

    [Fact]
    public async Task Each_type_of_result_is_published_on_its_own()
    {
        var student = await StudentAsync();
        var semester = await SemesterAsync();
        await ResultAsync(student, semester, await CourseAsync());
        await CloseAsync(student, semester);

        var hidden = (await TranscriptAsync(student)).List("semesters").Single();
        Assert.All(["semesterGpa", "cumulativeGpa", "standing", "earnedCredits"],
            field => Assert.True(hidden.IsNull(field), field));
        Assert.False(hidden.GetProperty("resultsPublished").GetBoolean());

        await PublishAsync(semester, ResultType.Final);
        var graded = (await TranscriptAsync(student)).List("semesters").Single();
        Assert.Equal((true, 3), (graded.GetProperty("resultsPublished").GetBoolean(), graded.Int("earnedCredits")));
        Assert.True(graded.IsNull("semesterGpa") && graded.IsNull("cumulativeGpa"));

        await PublishAsync(semester, ResultType.SemesterGpa);
        var term = (await TranscriptAsync(student)).List("semesters").Single();
        Assert.Equal(3.00m, term.Decimal("semesterGpa"));
        Assert.True(term.IsNull("cumulativeGpa") && term.IsNull("standing"));
    }

    [Fact]
    public async Task Withdrawing_a_publication_hides_the_results_again()
    {
        var student = await StudentAsync();
        var semester = await SemesterAsync();
        await ResultAsync(student, semester, await CourseAsync());
        await PublishAsync(semester, ResultType.Final);
        Assert.Equal("Passed", await StatusAsync());

        await DbAsync(async db =>
        {
            (await db.GradePublications.SingleAsync(p => p.SemesterId == semester.SemesterId, Token))
                .Unpublish(student.UserId);
            return await db.SaveChangesAsync(Token);
        });

        Assert.Equal("Registered", await StatusAsync());

        async Task<string?> StatusAsync() => (await TranscriptAsync(student)).List("semesters").Single()
            .List("courses").Single().Text("status");
    }

    [Fact]
    public async Task A_program_publication_reaches_only_its_students()
    {
        var (computing, physics) = (await StudentAsync(), await StudentAsync());
        await StreamAsync(computing, programId: 2);
        await StreamAsync(physics, programId: 6);
        var semester = await SemesterAsync();
        var course = await CourseAsync();
        await ResultAsync(computing, semester, course);
        await ResultAsync(physics, semester, course);
        await PublishAsync(semester, 2, ResultType.Final);

        Assert.Equal(3, (await TranscriptAsync(computing)).Int("earnedCredits"));
        Assert.Equal(0, (await TranscriptAsync(physics)).Int("earnedCredits"));
    }

    [Fact]
    public async Task A_course_dropped_in_the_first_week_is_not_an_attempt()
    {
        var student = await StudentAsync();
        var id = (await EnrollAsync(student, await SemesterAsync(), await CourseAsync())).EnrollmentId;
        await DbAsync(async db =>
        {
            (await db.Enrollments.SingleAsync(e => e.EnrollmentId == id, Token)).Drop();
            return await db.SaveChangesAsync(Token);
        });

        Assert.Empty((await TranscriptAsync(student)).List("semesters"));
    }
}
