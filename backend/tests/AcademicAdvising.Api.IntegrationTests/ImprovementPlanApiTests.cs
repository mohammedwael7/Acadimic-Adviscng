using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>
/// The system suggests the six courses of the scenario (18 hours). The advisor swaps the last one for a choice.
/// </summary>
public abstract class ImprovementPlanTest(SqlServerFixture sql) : RegistrationApiTest(sql)
{
    protected const string Plans = "improvement-plans";

    protected Student Student { get; private set; } = null!;
    protected Session Own { get; private set; } = null!;
    protected Session Staff { get; private set; } = null!;
    protected long RiskId { get; private set; }

    protected async Task StartAsync()
    {
        await PrepareAsync();
        var advisor = await AdvisorAsync();
        (Student, Own) = await JoinedStudentAsync(advisor);
        Staff = await SessionAsync(LoginAsync(advisor.User));
        RiskId = await RiskAsync(Student);
    }

    protected Task<long> RiskAsync(Student student, bool resolved = false) => DbAsync(async db =>
    {
        var run = new RiskDetectionRun(RunTrigger.Manual, SemesterId, UtcNow);
        var risk = new AcademicRisk(student.StudentId, SemesterId, RiskType.RepeatedFailure,
            new(RiskSeverity.High, "رسوب متكرر"), run, UtcNow, $"{Next()}");
        if (resolved)
        {
            risk.Resolve(run, UtcNow);
        }

        db.Add(risk);
        await db.SaveChangesAsync(Token);
        return risk.RiskId;
    });

    protected Task<int> WarningAsync(WarningReason reason) => DbAsync(async db =>
    {
        var warning = new AcademicWarning(Student.StudentId, SemesterId, 1, reason, 0.9m, UtcNow);
        db.Add(warning);
        await db.SaveChangesAsync(Token);
        return warning.WarningId;
    });

    protected object Step(Course course, string? change, string action = "AdjustLoad") => new
    {
        actionType = action,
        courseId = course.CourseId,
        targetSemesterId = SemesterId,
        changeType = change,
        reasonText = "سبب الخطوة",
    };

    protected object[] Swap => [Step(Scenario.Courses[5], "Removed"), Step(Scenario.Choices[0], "Added")];

    protected object Body(object[]? items = null, long? riskId = null, int? warningId = null, string goals = "رفع المعدل") =>
        new
        {
            studentId = Student.StudentId,
            riskId = riskId ?? (warningId is null ? RiskId : null),
            warningId,
            rationale = "رسوب في مقرر أساسي",
            goals,
            startDate = "2027-02-01",
            targetDate = "2027-06-30",
            items = items ?? Swap,
        };

    protected Task<JsonElement> CreateAsync(object? body = null) =>
        OkAsync(HttpMethod.Post, Plans, Staff, body ?? Body());

    protected async Task<string[]> RefusalsAsync(object body) =>
        Fails((await RefusedAsync(HttpMethod.Post, Plans, Staff, 422, "RULE_VIOLATION", body)).GetProperty("errors"));

    protected async Task<JsonElement[]> ListAsync(Session session, object? student = null) =>
        [.. (await OkAsync(HttpMethod.Get, $"{Plans}?studentId={student ?? "me"}", session)).EnumerateArray()];

    protected static int Id(JsonElement plan) => plan.GetProperty("improvementPlanId").GetInt32();

    protected Task<List<string>> NoticesAsync() => DbAsync(db => db.Notifications
        .Where(n => n.UserId == Student.UserId && n.Channel == NotificationChannel.InApp
            && n.Category == NotificationCategory.ImprovementPlan)
        .OrderBy(n => n.NotificationId).Select(n => n.Type).ToListAsync(Token));

    protected Task<List<AuditLog>> AuditsAsync() => DbAsync(db => db.AuditLogs
        .Where(a => a.AffectedUserId == Student.UserId && a.ActionCategory == AuditCategory.PlanChange)
        .OrderBy(a => a.AuditLogId).ToListAsync(Token));
}

[Trait("Task", "T30.2")]
public sealed class CreateImprovementPlanTests(SqlServerFixture sql) : ImprovementPlanTest(sql)
{
    [Fact]
    public async Task The_student_sees_the_saved_plan_and_its_difference_from_the_term()
    {
        await StartAsync();
        Assert.Empty(await ListAsync(Own));

        var response = await SendAsync(HttpMethod.Post, Plans, Staff.AccessToken, Body());

        Assert.Equal(201, (int)response.StatusCode);
        var plan = Assert.Single(await ListAsync(Own));
        Assert.Equal(("Active", RiskId, "رفع المعدل", "2027-06-30"), (plan.Text("status"),
            plan.GetProperty("riskId").GetInt64(), plan.Text("goals"), plan.Text("targetDate")));
        Assert.Equal(
            [(Scenario.Courses[5].CourseCode, "Removed", "First"), (Scenario.Choices[0].CourseCode, "Added", "First")],
            plan.List("items").Select(i => (i.Text("courseCode"), i.Text("changeType"), i.Text("targetTerm"))));
        Assert.Equal(plan.GetRawText(), Assert.Single(await ListAsync(Staff, Student.StudentId)).GetRawText());
    }

    [Fact]
    public async Task Saving_is_audited_and_the_student_is_told()
    {
        await StartAsync();

        var id = Id(await CreateAsync());

        Assert.Equal(["IMPROVEMENT_PLAN_CREATED"], await NoticesAsync());
        var audit = Assert.Single(await AuditsAsync());
        Assert.Equal((Staff.User.UserId, $"{id}", null), (audit.UserId, audit.EntityId, audit.OldValues));
        Assert.Contains("رفع المعدل", audit.NewValues);
        Assert.DoesNotContain(Student.StudentNumber, audit.NewValues);
    }

    [Fact]
    public async Task A_plan_needs_an_open_risk_or_an_active_warning_of_the_student()
    {
        await StartAsync();
        var noCause = new { Student.StudentId, goals = "هدف", startDate = "2027-02-01", items = Swap };

        Assert.Equal(["PLAN_NEEDS_CAUSE"], await RefusalsAsync(noCause));
        Assert.Equal(["RISK_NOT_OPEN"], await RefusalsAsync(Body(riskId: await RiskAsync(Student, resolved: true))));
        Assert.Equal(["RISK_NOT_OPEN"], await RefusalsAsync(Body(riskId: await RiskAsync(await StudentAsync()))));
        Assert.Equal(["WARNING_NOT_ACTIVE"], await RefusalsAsync(Body(warningId: int.MaxValue)));

        // It would tell the student about a result that is not published.
        Assert.Equal(["RESULT_NOT_PUBLISHED"],
            await RefusalsAsync(Body(warningId: await WarningAsync(WarningReason.LowCgpa))));
        Assert.Empty(await ListAsync(Own));

        await CreateAsync(Body(warningId: await WarningAsync(WarningReason.Other)));
    }

    [Fact]
    public async Task Three_added_courses_are_refused()
    {
        await StartAsync();

        Assert.Contains("PLAN_CHANGE_LIMIT",
            await RefusalsAsync(Body([.. Scenario.Choices.Select(c => Step(c, "Added"))])));
    }

    [Fact]
    public async Task A_course_that_the_student_cannot_register_is_refused()
    {
        await StartAsync();
        var outside = await DbAsync(db => Scenario.On(db).AddOutsideCourseAsync());

        Assert.Equal(["LEVEL"], await RefusalsAsync(Body([Step(Scenario.HigherCourse, "Added")])));
        Assert.Contains("IN_CURRICULUM", await RefusalsAsync(Body([Step(outside, "Added")])));
        Assert.Equal(["CREDIT_MAX"], await RefusalsAsync(Body([Step(Scenario.Choices[0], "Added")])));
        Assert.Equal(["NOT_IN_SYSTEM_PLAN"], await RefusalsAsync(Body([Step(Scenario.Choices[0], null)])));
    }

    [Fact]
    public async Task A_step_without_a_semester_still_belongs_to_the_students_plan()
    {
        await StartAsync();
        var outside = await DbAsync(db => Scenario.On(db).AddOutsideCourseAsync());

        Assert.Equal(["IN_CURRICULUM"], await RefusalsAsync(Body([Later(outside)])));
        var plan = await CreateAsync(Body([Later(Scenario.HigherCourse), new { actionType = "Other", reasonText = "ذاكر يوميًا" }]));
        Assert.Equal(["PrioritizePrereq", "Other"], plan.List("items").Select(i => i.Text("actionType")));

        static object Later(Course course) =>
            new { actionType = "PrioritizePrereq", courseId = course.CourseId, reasonText = "سبب" };
    }

    [Fact]
    public async Task An_unpublished_result_is_not_revealed()
    {
        await StartAsync();
        await ArrangeAsync(s => s.AddPastResultAsync(Student, s.Courses[0], passed: false));

        Assert.Equal(["NOT_AVAILABLE_NOW"], await RefusalsAsync(Body([Step(Scenario.Courses[0], "Added")])));
    }

    [Fact]
    public async Task A_closed_or_unknown_semester_is_refused()
    {
        await StartAsync();
        var past = await DbAsync(db => Scenario.On(db).AddPastResultAsync(Student, Scenario.Courses[0], passed: false));

        Assert.Equal(["SEMESTER_CLOSED"], await RefusalsAsync(Body([In(past.SemesterId)])));
        await RefusedAsync(HttpMethod.Post, Plans, Staff, 400, "INVALID_REQUEST", Body([In(int.MaxValue)]));

        object In(int semesterId) => new
        {
            actionType = "RepeatCourse", courseId = Scenario.Courses[1].CourseId, targetSemesterId = semesterId,
            changeType = "Added", reasonText = "سبب",
        };
    }

    [Fact]
    public async Task Incomplete_input_is_refused()
    {
        await StartAsync();
        object[] bodies =
        [
            Body(items: []), Body(goals: " "), Body([new { actionType = "Other" }]),
            Body([new { actionType = "RepeatCourse", changeType = "Added", reasonText = "سبب" }]),
            new { Student.StudentId, riskId = RiskId, goals = "هدف", startDate = "2027-02-01", targetDate = "2027-01-01", items = Swap },
        ];

        foreach (var body in bodies)
        {
            await RefusedAsync(HttpMethod.Post, Plans, Staff, 400, "INVALID_REQUEST", body);
        }
    }

    [Fact]
    public async Task Only_the_current_advisor_writes()
    {
        await StartAsync();
        var stranger = await SessionAsync(LoginAsync((await AdvisorAsync()).User));

        await RefusedAsync(HttpMethod.Post, Plans, Own, 403, "FORBIDDEN", Body());
        await RefusedAsync(HttpMethod.Post, Plans, stranger, 404, "NOT_FOUND", Body());
        await RefusedAsync(HttpMethod.Get, $"{Plans}?studentId={Student.StudentId}", stranger, 404, "NOT_FOUND");
        await RefusedAsync(HttpMethod.Get, $"{Plans}?studentId={Student.StudentId}",
            await SessionAsync(LoginAsync(await StudentAsync())), 404, "NOT_FOUND");
    }

    [Fact]
    public async Task Several_active_plans_share_the_limit()
    {
        await StartAsync();
        await CreateAsync();

        // The second problem has its own plan. Together they add two courses and remove two.
        await CreateAsync(Body([Step(Scenario.Courses[4], "Removed"), Step(Scenario.Choices[1], "Added")],
            riskId: await RiskAsync(Student)));

        Assert.Equal(["Active", "Active"], (await ListAsync(Own)).Select(p => p.Text("status")));
        Assert.Contains("PLAN_CHANGE_LIMIT", await RefusalsAsync(Body([Step(Scenario.Courses[3], "Removed")])));
        await CreateAsync(Body([Step(Scenario.Courses[0], null)]));
    }

    [Fact]
    public async Task Plans_written_at_the_same_time_do_not_pass_the_limit_together()
    {
        await StartAsync();

        // Each one alone is fine: it removes one course and leaves enough hours.
        var responses = await Task.WhenAll(Scenario.Courses.Take(5).Select(c =>
            SendAsync(HttpMethod.Post, Plans, Staff.AccessToken, Body([Step(c, "Removed")]))));

        Assert.All(responses, r => Assert.Contains((int)r.StatusCode, (int[])[201, 409, 422]));
        Assert.InRange(await DbAsync(db => db.ImprovementPlanItems.CountAsync(
            i => i.TargetSemesterId == SemesterId, Token)), 1, 2);
    }

    [Fact]
    public async Task A_semester_whose_registration_is_over_is_not_changed_any_more()
    {
        await StartAsync();
        await ArrangeAsync(s => s.ClosePeriodAsync());

        Assert.Equal(["REGISTRATION_CLOSED"], await RefusalsAsync(Body()));
    }
}

[Trait("Task", "T30.3")]
public sealed class ChangeImprovementPlanTests(SqlServerFixture sql) : ImprovementPlanTest(sql)
{
    private Task<JsonElement> UpdateAsync(int id, object body, Session? session = null) =>
        OkAsync(HttpMethod.Put, $"{Plans}/{id}", session ?? Staff, body);

    [Fact]
    public async Task A_change_replaces_the_steps_and_keeps_the_old_ones_in_the_audit()
    {
        await StartAsync();
        var id = Id(await CreateAsync());

        var plan = await UpdateAsync(id, Body([Step(Scenario.Courses[0], null, "RepeatCourse")], goals: "هدف معدل"));

        Assert.Equal("هدف معدل", plan.Text("goals"));
        Assert.Equal("RepeatCourse", Assert.Single(plan.List("items")).Text("actionType"));
        Assert.Equal(["IMPROVEMENT_PLAN_CREATED", "IMPROVEMENT_PLAN_CHANGED"], await NoticesAsync());
        var audit = (await AuditsAsync())[1];
        Assert.Contains("رفع المعدل", audit.OldValues);
        Assert.Contains("Removed", audit.OldValues);
        Assert.Contains("هدف معدل", audit.NewValues);
        Assert.Equal(1, await DbAsync(db => db.ImprovementPlanItems.CountAsync(i => i.ImprovementPlanId == id, Token)));
    }

    [Fact]
    public async Task Saving_the_same_plan_again_tells_nobody()
    {
        await StartAsync();
        var id = Id(await CreateAsync());

        await UpdateAsync(id, Body());

        Assert.Single(await NoticesAsync());
        Assert.Single(await AuditsAsync());
    }

    [Fact]
    public async Task The_text_can_change_after_an_added_course_is_not_offered_any_more()
    {
        await StartAsync();
        var id = Id(await CreateAsync());
        await ArrangeAsync(s => s.OfferAsync(s.Choices[0], active: false));

        Assert.Equal("هدف جديد", (await UpdateAsync(id, Body(goals: "هدف جديد"))).Text("goals"));
    }

    [Fact]
    public async Task New_steps_are_checked_like_those_of_a_new_plan()
    {
        await StartAsync();
        var id = Id(await CreateAsync());

        var refused = await RefusedAsync(HttpMethod.Put, $"{Plans}/{id}", Staff, 422, "RULE_VIOLATION",
            Body([Step(Scenario.HigherCourse, "Added")]));

        Assert.Equal(["LEVEL"], Fails(refused.GetProperty("errors")));
        Assert.Equal(2, Assert.Single(await ListAsync(Own)).List("items").Count);
    }

    [Fact]
    public async Task A_plan_can_be_changed_until_registration_is_over_and_closed_after_it()
    {
        await StartAsync();
        var id = Id(await CreateAsync());
        await UpdateAsync(id, Body(goals: "قبل انتهاء التسجيل"));
        await ArrangeAsync(s => s.MoveToPeriodAsync(PeriodType.AddDrop));

        await RefusedAsync(HttpMethod.Put, $"{Plans}/{id}", Staff, 409, "REGISTRATION_CLOSED", Body(goals: "بعده"));

        Assert.Equal("قبل انتهاء التسجيل", Assert.Single(await ListAsync(Own)).Text("goals"));
        await OkAsync(HttpMethod.Post, $"{Plans}/{id}/close", Staff, new { status = "Completed", outcomeNote = "نتيجة" });
    }

    [Fact]
    public async Task The_registration_is_over_at_its_time_even_if_nobody_closed_it()
    {
        await StartAsync();
        var id = Id(await CreateAsync());
        await DbAsync(async db =>
        {
            var period = await db.RegistrationPeriods.SingleAsync(p => p.SemesterId == SemesterId, Token);
            period.Reschedule(UtcNow.AddDays(-3), UtcNow.AddMinutes(-1));
            return await db.SaveChangesAsync(Token);
        });

        await RefusedAsync(HttpMethod.Put, $"{Plans}/{id}", Staff, 409, "REGISTRATION_CLOSED", Body(goals: "هدف آخر"));
    }

    [Fact]
    public async Task The_outcome_of_a_closed_plan_can_be_corrected_with_an_audit()
    {
        await StartAsync();
        var id = Id(await CreateAsync());
        var path = $"{Plans}/{id}/outcome";
        await RefusedAsync(HttpMethod.Put, path, Staff, 409, "PLAN_ACTIVE", new { status = "Completed", outcomeNote = "نتيجة" });
        var closed = await OkAsync(HttpMethod.Post, $"{Plans}/{id}/close", Staff,
            new { status = "Cancelled", outcomeNote = "أُغلقت بالخطأ" });
        await ArrangeAsync(s => s.ClosePeriodAsync());

        var plan = await OkAsync(HttpMethod.Put, path, Staff, new { status = "Completed", outcomeNote = "تحسن المعدل" });

        Assert.Equal(("Completed", "تحسن المعدل", closed.Text("closedAt")),
            (plan.Text("status"), plan.Text("outcomeNote"), plan.Text("closedAt")));
        var audit = (await AuditsAsync())[^1];
        Assert.Equal("IMPROVEMENT_PLAN_CORRECTED", audit.Action);
        Assert.Contains("أُغلقت بالخطأ", audit.OldValues);
        Assert.Contains("تحسن المعدل", audit.NewValues);
        await RefusedAsync(HttpMethod.Put, path, Staff, 400, "INVALID_REQUEST", new { status = "Active", outcomeNote = "نتيجة" });
        await RefusedAsync(HttpMethod.Put, path, Own, 403, "FORBIDDEN", new { status = "Completed", outcomeNote = "نتيجة" });
    }

    [Theory]
    [InlineData("Completed")]
    [InlineData("Cancelled")]
    public async Task Closing_needs_an_outcome_and_is_final(string status)
    {
        await StartAsync();
        var id = Id(await CreateAsync());
        await RefusedAsync(HttpMethod.Post, $"{Plans}/{id}/close", Staff, 400, "INVALID_REQUEST", new { status });
        await RefusedAsync(HttpMethod.Post, $"{Plans}/{id}/close", Staff, 400, "INVALID_REQUEST",
            new { status = "Active", outcomeNote = "نتيجة" });

        var plan = await OkAsync(HttpMethod.Post, $"{Plans}/{id}/close", Staff, new { status, outcomeNote = "تحسن المعدل" });

        Assert.Equal((status, "تحسن المعدل"), (plan.Text("status"), plan.Text("outcomeNote")));
        Assert.False(plan.IsNull("closedAt"));
        Assert.Equal("IMPROVEMENT_PLAN_CLOSED", (await NoticesAsync())[^1]);
        Assert.Contains("تحسن المعدل", (await AuditsAsync())[^1].NewValues);
        await RefusedAsync(HttpMethod.Put, $"{Plans}/{id}", Staff, 409, "PLAN_CLOSED", Body());
        await RefusedAsync(HttpMethod.Post, $"{Plans}/{id}/close", Staff, 409, "PLAN_CLOSED",
            new { status, outcomeNote = "نتيجة أخرى" });

        // The closed plan stays as history, below the next one.
        await CreateAsync();
        Assert.Equal(["Active", status], (await ListAsync(Own)).Select(p => p.Text("status")));
    }

    [Fact]
    public async Task The_new_advisor_takes_over_and_the_former_one_loses_access()
    {
        await StartAsync();
        var id = Id(await CreateAsync());
        await DbAsync(async db =>
        {
            (await db.AdvisorAssignments.SingleAsync(a => a.StudentId == Student.StudentId, Token))
                .End(Scenario.Semester.StartDate.AddDays(1));
            return await db.SaveChangesAsync(Token);
        });
        var next = await AdvisorAsync();
        await AssignAsync(Student, next);

        await RefusedAsync(HttpMethod.Put, $"{Plans}/{id}", Staff, 404, "NOT_FOUND", Body());
        await RefusedAsync(HttpMethod.Post, $"{Plans}/{id}/close", Staff, 404, "NOT_FOUND",
            new { status = "Completed", outcomeNote = "نتيجة" });
        await UpdateAsync(id, Body(goals: "هدف المرشد الجديد"), await SessionAsync(LoginAsync(next.User)));
        await RefusedAsync(HttpMethod.Put, $"{Plans}/{id}", Own, 403, "FORBIDDEN", Body());
    }
}

/// <summary>Acceptance scenario 12 of the SRS, together with the registration.</summary>
[Trait("Gate", "T30")]
public sealed class ImprovementPlanGateTests(SqlServerFixture sql) : ImprovementPlanTest(sql)
{
    [Fact]
    public async Task The_plan_guides_the_registration_and_registers_nothing()
    {
        await StartAsync();
        var path = $"students/me/recommendations/system?semesterId={SemesterId}";
        var before = await OkAsync(HttpMethod.Get, path, Own);
        await CreateAsync();
        Assert.Equal(before.GetRawText(), (await OkAsync(HttpMethod.Get, path, Own)).GetRawText());
        Assert.Empty((await OkAsync(HttpMethod.Get, $"students/me/enrollments?semesterId={SemesterId}", Own))
            .GetProperty("courses").EnumerateArray());

        // The button still adds the system's plan as it is, and then the student applies the difference.
        var draft = await OkAsync(HttpMethod.Post, "registration-requests", Own, new { semesterId = SemesterId });
        var request = $"registration-requests/{draft.Int("requestId")}";
        var added = await OkAsync(HttpMethod.Post, $"{request}/items/from-recommendation", Own,
            new { recommendationSetId = before.Int("setId"), rowVersion = draft.Text("rowVersion") });
        Assert.Equal(6, added.List("added").Count);
        var changed = await OkAsync(HttpMethod.Put, $"{request}/items", Own, new
        {
            courseIds = (int[])[.. Scenario.FifteenHours, Scenario.Choices[0].CourseId],
            rowVersion = added.Text("rowVersion"),
        });
        var checkedRequest = await OkAsync(HttpMethod.Post, $"{request}/validate", Own);

        Assert.DoesNotContain("خارج التوصيات", checkedRequest.GetRawText());
        Assert.DoesNotContain("\"severity\":\"Fail\"", checkedRequest.GetRawText());
        Assert.NotEqual(added.Text("rowVersion"), changed.Text("rowVersion"));
    }
}
