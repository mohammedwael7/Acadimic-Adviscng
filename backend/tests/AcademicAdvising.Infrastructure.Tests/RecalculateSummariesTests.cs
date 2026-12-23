using AcademicAdvising.Application.AcademicRecords;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T06.6")]
[Trait("Gate", "T06")]
public sealed class RecalculateSummariesTests(SqlServerFixture fixture) : DatabaseTest(fixture)
{
    private const int CollegeCategory = 2;

    private async Task<Result<RecalculatedSummaries>> RunAsync(int studentId)
    {
        Db.ChangeTracker.Clear();
        return await Get<ICommandHandler<RecalculateStudentSummaries, RecalculatedSummaries>>()
            .HandleAsync(new(studentId), Token);
    }

    [Fact]
    public async Task Closed_semesters_get_their_summary_and_the_student_moves_up()
    {
        var (student, first, second) = await StudentWithTwoClosedSemestersAsync();

        var result = await RunAsync(student.StudentId);

        Assert.Equal(new RecalculatedSummaries(2, 2, StandingCode.Good, false), result.Value);
        var rows = await SummariesAsync(student.StudentId);
        Assert.Equal([first.SemesterId, second.SemesterId], rows.Select(r => r.SemesterId));

        // First: 4 passes with 3.0 and 1 failure, 36 / 15. Second: 4 passes with 3.0. Together 72 / 27.
        Assert.Equal((2.40m, 2.40m, (byte)1), (rows[0].SemesterGpa, rows[0].CumulativeGpa, rows[0].AcademicLevel));
        Assert.Equal((3.00m, 2.67m, (byte)2), (rows[1].SemesterGpa, rows[1].CumulativeGpa, rows[1].AcademicLevel));
        Assert.Equal((27, 24), (rows[1].CumulativeAttemptedCredits, rows[1].CumulativeEarnedCredits));
        Assert.Equal(2, (await Db.Students.SingleAsync(s => s.StudentId == student.StudentId, Token)).AcademicLevel);
    }

    [Fact]
    public async Task Running_again_updates_the_same_rows()
    {
        var (student, _, _) = await StudentWithTwoClosedSemestersAsync();
        await RunAsync(student.StudentId);
        var before = await SummariesAsync(student.StudentId);

        await RunAsync(student.StudentId);

        var after = await SummariesAsync(student.StudentId);
        Assert.Equal(before.Select(s => (s.SummaryId, s.CumulativeGpa)), after.Select(s => (s.SummaryId, s.CumulativeGpa)));
        Assert.Equal(2, (await Db.Students.SingleAsync(s => s.StudentId == student.StudentId, Token)).AcademicLevel);
    }

    [Fact]
    public async Task Results_of_a_running_semester_wait_until_it_closes()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        await ResultAsync(student, semester, await CourseAsync(), "ب", 3m);

        Assert.Equal(0, (await RunAsync(student.StudentId)).Value.Semesters);
        Assert.Empty(await SummariesAsync(student.StudentId));
    }

    [Fact]
    public async Task An_unknown_student_is_not_found() =>
        Assert.Equal(ErrorType.NotFound, (await RunAsync(-1)).Error!.Type);

    [Fact]
    public async Task A_rule_applies_from_its_own_semester_on()
    {
        var (first, second) = (await SemesterAsync(), await LaterSemesterAsync());
        await SaveAsync(new AcademicRule(AcademicRuleCodes.StreamingCapacity, RuleValueType.Int, "45", false, "OWNER",
            effectiveFromSemesterId: second.SemesterId));
        await SaveAsync(new AcademicRule(AcademicRuleCodes.StreamingCapacity, RuleValueType.Int, "30", false, "OWNER",
            programId: 2, effectiveFromSemesterId: second.SemesterId));

        Assert.Equal(60, await CapacityAsync(null, first));
        Assert.Equal(45, await CapacityAsync(null, second));
        Assert.Equal(60, await CapacityAsync(2, first));
        Assert.Equal(30, await CapacityAsync(2, second));

        async Task<int> CapacityAsync(int? program, Semester semester) => new RuleSet(
            await Get<IAcademicRuleRepository>().GetActiveAsync(program, semester.SemesterId, Token))
            .Int(AcademicRuleCodes.StreamingCapacity);
    }

    [Fact]
    public async Task The_curriculum_joins_the_division_plan_and_the_program_plan()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var (divisionCourse, programCourse) = (await CourseAsync(), await CourseAsync());
        var division = StudyPlan.ForDivision(1, "خطة الشعبة", 1, semester.SemesterId, 30);
        division.AddRequiredCourse(divisionCourse.CourseId, CollegeCategory, 3, 1, 1);
        division.SetRequirement(CollegeCategory, 30);
        var program = StudyPlan.ForProgram(1, "خطة البرنامج", 1, semester.SemesterId, 108);
        program.AddElectiveCourse(programCourse.CourseId, 3, program.AddElectiveGroup("اختياري", 3, 1), 2, 2, 1);
        program.SetRequirement(3, 108);
        await SaveAsync(division);
        await SaveAsync(program);
        var old = new StudentStudyPlan(student.StudentId, division.StudyPlanId, Today);
        old.End(Today.AddDays(30));
        await SaveAsync(old);
        await SaveAsync(new StudentStudyPlan(student.StudentId, program.StudyPlanId, Today.AddDays(30)));

        var map = await Get<ICurriculumRepository>().GetForStudentAsync(student.StudentId, Token);

        // The catalog gives both courses 3 hours, and the program's plan gives its course 2.
        Assert.Equal([(divisionCourse.CourseId, (byte?)1, 3, "COLL"), (programCourse.CourseId, (byte?)2, 2, "MAJOR")],
            map.Courses.OrderBy(c => c.Level).Select(c => (c.CourseId, c.Level, (int)c.CreditHours, c.Category)));
        Assert.Equal((3, 1), (map.Groups.Single().RequiredCredits, map.Groups.Single().RequiredCourses!.Value));
        Assert.Equal((30, 108), (map.RequiredCredits["COLL"], map.RequiredCredits["MAJOR"]));
    }

    private Task<List<StudentSemesterSummary>> SummariesAsync(int studentId) => Db.StudentSemesterSummaries
        .AsNoTracking().Where(s => s.StudentId == studentId).OrderBy(s => s.Semester.StartDate).ToListAsync(Token);

    private Task<Semester> LaterSemesterAsync() => SaveAsync(
        new Semester("2026/2027", Term.Second, Today.AddDays(130), Today.AddDays(235)));

    private async Task<(Student, Semester, Semester)> StudentWithTwoClosedSemestersAsync()
    {
        // The later semester gets the lower id, so ordering by id instead of by date would fail.
        var second = await LaterSemesterAsync();
        var first = await SemesterAsync();
        var student = await StudentAsync(first);
        var plan = StudyPlan.ForDivision(1, "خطة الشعبة", 1, first.SemesterId, 30);
        var courses = new List<Course>();
        for (var i = 0; i < 10; i++)
        {
            courses.Add(await CourseAsync());
            plan.AddRequiredCourse(courses[i].CourseId, CollegeCategory, 3, 1, 1);
        }

        await SaveAsync(plan);
        await SaveAsync(new StudentStudyPlan(student.StudentId, plan.StudyPlanId, Today));
        for (var i = 0; i < 4; i++)
        {
            await ResultAsync(student, first, courses[i], "ب", 3m);
            await ResultAsync(student, second, courses[5 + i], "ب", 3m);
        }

        await ResultAsync(student, first, courses[4], GradeScale.Failed, 0m);
        foreach (var semester in new[] { first, second })
        {
            semester.Start();
            semester.Close();
        }

        await Db.SaveChangesAsync(Token);
        return (student, first, second);
    }

    private async Task ResultAsync(Student student, Semester semester, Course course, string letter, decimal points)
    {
        var offering = await SaveAsync(new CourseOffering(course.CourseId, semester.SemesterId));
        var enrollment = Enrollment.Register(student.StudentId, offering, 3, 1, student.UserId);
        enrollment.Complete(
            await Db.GradeScales.SingleAsync(g => g.GradeLetter == letter, Token), points, null, null, null, Now);
        await SaveAsync(enrollment);
    }
}
