using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration.Rules;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The steps of one registration, as a client does them.</summary>
public abstract class RegistrationRequestTest(SqlServerFixture sql) : RegistrationApiTest(sql)
{
    protected const string Requests = "registration-requests";

    protected static string Path(JsonElement request, string? action = null) =>
        $"{Requests}/{request.GetProperty("requestId").GetInt32()}{(action is null ? "" : $"/{action}")}";

    protected static string Version(JsonElement request) => request.GetProperty("rowVersion").GetString()!;

    protected static int[] Items(JsonElement request) =>
        [.. request.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("courseId").GetInt32()).Order()];

    protected static JsonElement Results(JsonElement request) =>
        request.GetProperty("validation").GetProperty("results");

    protected Task<JsonElement> StartAsync(Session session, Student? student = null, string? reason = null) => OkAsync(
        HttpMethod.Post, Requests, session,
        new { studentId = student?.StudentId, semesterId = SemesterId, reason });

    protected Task<JsonElement> ChooseAsync(Session session, JsonElement request, params int[] courseIds) => OkAsync(
        HttpMethod.Put, Path(request, "items"), session, new { courseIds, rowVersion = Version(request) });

    protected Task<JsonElement> ConfirmAsync(Session session, JsonElement request) => OkAsync(
        HttpMethod.Post, Path(request, "confirm"), session, new { rowVersion = Version(request) });

    protected Task<JsonElement> ConfirmRefusedAsync(Session session, JsonElement request, int status, string code) =>
        RefusedAsync(HttpMethod.Post, Path(request, "confirm"), session, status, code,
            new { rowVersion = Version(request) });

    /// <summary>Starts a request, chooses the courses and confirms it.</summary>
    protected async Task<JsonElement> RegisterAsync(Session session, params int[] courseIds) =>
        await ConfirmAsync(session, await ChooseAsync(session, await StartAsync(session), courseIds));

    protected Task<List<Enrollment>> EnrollmentsAsync(Student student) => DbAsync(db => db.Enrollments.AsNoTracking()
        .Where(e => e.StudentId == student.StudentId && e.SemesterId == SemesterId).OrderBy(e => e.CourseId)
        .ToListAsync(Token));

    protected Task<int> GrantAsync(Student student, string ruleCode) => DbAsync(async db =>
    {
        var granted = new RuleOverride(
            student.StudentId, SemesterId, ruleCode, "سبب", "قرار مجلس 7", student.UserId, UtcNow);
        db.Add(granted);
        await db.SaveChangesAsync(Token);
        return granted.OverrideId;
    });
}

[Trait("Task", "T08.3")]
public sealed class RegistrationDraftApiTests(SqlServerFixture sql) : RegistrationRequestTest(sql)
{
    [Fact]
    public async Task A_draft_is_saved_and_opens_again_with_its_courses()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var draft = await StartAsync(session);
        Assert.Equal(("Draft", "Self"), (draft.GetProperty("status").GetString(), draft.GetProperty("mode").GetString()));

        var chosen = await ChooseAsync(session, draft, Scenario.FifteenHours);
        var again = await StartAsync(session);
        var read = await OkAsync(HttpMethod.Get, Path(draft), session);

        Assert.Equal(Scenario.FifteenHours.Order(), Items(chosen));
        Assert.NotEqual(Version(draft), Version(chosen));
        Assert.Equal(chosen.GetRawText(), again.GetRawText());
        Assert.Equal(chosen.GetRawText(), read.GetRawText());
        var validation = read.GetProperty("validation");
        Assert.True(validation.GetProperty("canConfirm").GetBoolean());
        Assert.Equal(15, validation.GetProperty("totalCredits").GetInt32());
    }

    [Fact]
    public async Task A_draft_with_broken_rules_is_saved_and_says_what_is_wrong()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var draft = await ChooseAsync(session, await StartAsync(session), Scenario.HigherCourse.CourseId);

        Assert.Equal(["LEVEL", "CREDIT_MIN"], Fails(Results(draft)));
        Assert.Equal(Scenario.HigherCourse.CourseCode, Results(draft).EnumerateArray()
            .Single(r => r.GetProperty("ruleCode").GetString() == "LEVEL").GetProperty("courseCode").GetString());
        Assert.False(draft.GetProperty("validation").GetProperty("canConfirm").GetBoolean());
    }

    [Fact]
    public async Task Validating_keeps_the_results_with_the_request()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var draft = await ChooseAsync(session, await StartAsync(session), Scenario.HigherCourse.CourseId);

        var answer = await OkAsync(HttpMethod.Post, Path(draft, "validate"), session);

        Assert.Equal(["LEVEL", "CREDIT_MIN"], Fails(Results(answer)));
        var id = draft.GetProperty("requestId").GetInt32();
        var saved = await DbAsync(db => db.Set<Domain.Registration.RegistrationValidationResult>()
            .Where(r => r.RequestId == id).ToListAsync(Token));
        Assert.Equal(Results(answer).GetArrayLength(), saved.Count);
        Assert.NotNull(saved.Single(r => r.RuleCode == "LEVEL").ItemId);
        await ChooseAsync(session, answer, Scenario.FifteenHours);
    }

    [Fact]
    public async Task An_old_version_cannot_overwrite_a_newer_one()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var first = await StartAsync(session);
        await ChooseAsync(session, first, Scenario.Courses[0].CourseId);

        await RefusedAsync(HttpMethod.Put, Path(first, "items"), session, 409, "CONFLICT",
            new { courseIds = new[] { Scenario.Courses[1].CourseId }, rowVersion = Version(first) });
    }

    [Fact]
    public async Task Wrong_input_is_refused_with_its_field()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var draft = await StartAsync(session);
        var id = Scenario.Courses[0].CourseId;

        foreach (var (body, field) in new (object, string)[]
                 {
                     (new { courseIds = new[] { id, id }, rowVersion = Version(draft) }, "courseIds"),
                     (new { courseIds = new[] { 99999999 }, rowVersion = Version(draft) }, "courseIds"),
                     (new { courseIds = new[] { id } }, "rowVersion"),
                     (new { rowVersion = Version(draft) }, "courseIds"),
                 })
        {
            var problem = await RefusedAsync(
                HttpMethod.Put, Path(draft, "items"), session, 400, "INVALID_REQUEST", body);
            Assert.Equal(field, problem.GetProperty("errors")[0].GetProperty("field").GetString());
        }
    }

    [Fact]
    public async Task A_cancelled_request_is_closed_and_the_next_one_is_new()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var draft = await StartAsync(session);

        var cancelled = await OkAsync(HttpMethod.Post, Path(draft, "cancel"), session);

        Assert.Equal("Cancelled", cancelled.GetProperty("status").GetString());
        await RefusedAsync(HttpMethod.Post, Path(draft, "validate"), session, 409, "REQUEST_CLOSED");
        Assert.NotEqual(Path(draft), Path(await StartAsync(session)));
    }

    [Fact]
    public async Task No_draft_starts_outside_the_period()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.ClosePeriodAsync());

        var problem = await RefusedAsync(
            HttpMethod.Post, Requests, session, 422, "RULE_VIOLATION", new { semesterId = SemesterId });

        Assert.Equal(["PERIOD_OPEN"], Fails(problem.GetProperty("errors")));
    }

    [Fact]
    public async Task The_choices_move_to_the_next_period()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var old = await ChooseAsync(session, await StartAsync(session), Scenario.FifteenHours);
        await ArrangeAsync(s => s.MoveToPeriodAsync(PeriodType.Late));

        var draft = await StartAsync(session);

        Assert.NotEqual(Path(old), Path(draft));
        Assert.Equal("Late", draft.GetProperty("periodType").GetString());
        Assert.Equal(Items(old), Items(draft));
        Assert.Equal("Cancelled",
            (await OkAsync(HttpMethod.Get, Path(old), session)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task A_request_is_hidden_from_everybody_outside_the_scope()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var draft = await StartAsync(session);
        var (_, classmate) = await JoinedStudentAsync();
        var stranger = await SessionAsync(LoginAsync((await AdvisorAsync()).User));

        foreach (var other in new[] { classmate, stranger })
        {
            await RefusedAsync(HttpMethod.Get, Path(draft), other, 404, "NOT_FOUND");
            await RefusedAsync(HttpMethod.Post, Path(draft, "cancel"), other, 404, "NOT_FOUND");
            await RefusedAsync(HttpMethod.Put, Path(draft, "items"), other, 404, "NOT_FOUND",
                new { courseIds = Array.Empty<int>(), rowVersion = Version(draft) });
        }

        await RefusedAsync(HttpMethod.Get, $"{Requests}/99999999", session, 404, "NOT_FOUND");
    }

    [Fact]
    public async Task A_student_whose_file_is_not_active_reads_but_does_not_register()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var draft = await ChooseAsync(session, await StartAsync(session), Scenario.FifteenHours);
        await DbAsync(db => db.Students.Where(s => s.StudentId == student.StudentId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, StudentStatus.Suspended), Token));

        await OkAsync(HttpMethod.Get, Path(draft), session);
        await ConfirmRefusedAsync(session, draft, 403, "STUDENT_NOT_ACTIVE");
        await RefusedAsync(
            HttpMethod.Post, Requests, session, 403, "STUDENT_NOT_ACTIVE", new { semesterId = SemesterId });
    }

    [Fact]
    public async Task Two_starts_at_once_give_one_draft()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();

        var drafts = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => StartAsync(session)));

        Assert.Single(drafts.Select(d => Path(d)).Distinct());
    }
}

[Trait("Task", "T08.4")]
public sealed class RegistrationConfirmApiTests(SqlServerFixture sql) : RegistrationRequestTest(sql)
{
    [Fact]
    public async Task Confirming_registers_the_courses_at_once()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        await ArrangeAsync(async s => await PublishAsync(
            await s.AddPastResultAsync(student, s.Courses[0], passed: false, cgpa: 2.5m), student));

        var confirmed = await RegisterAsync(session, Scenario.FifteenHours);

        Assert.Equal("Confirmed", confirmed.GetProperty("status").GetString());
        Assert.Equal(15, confirmed.GetProperty("validation").GetProperty("totalCredits").GetInt32());
        Assert.NotEmpty(Results(confirmed).EnumerateArray());
        var rows = await EnrollmentsAsync(student);
        Assert.Equal(Scenario.FifteenHours.Order(), rows.Select(e => e.CourseId));
        Assert.All(rows, e => Assert.Equal(
            (EnrollmentStatus.Registered, EnrollmentMode.Self, student.UserId),
            (e.Status, e.RegistrationMode, e.RegisteredByUserId)));
        Assert.All(rows, e => Assert.Equal(e.CourseId == Scenario.Courses[0].CourseId ? 2 : 1, e.AttemptNo));
        Assert.All(rows, e => Assert.NotNull(e.RegistrationRequestItemId));
        var request = await DbAsync(db => db.RegistrationRequests.AsNoTracking()
            .SingleAsync(r => r.StudentId == student.StudentId, Token));
        Assert.Equal(((byte?)15, (decimal?)2.5m), (request.TotalCreditsAtSubmission, request.CgpaAtSubmission));

        var mine = await OkAsync(HttpMethod.Get, $"students/me/enrollments?semesterId={SemesterId}", session);
        Assert.Equal(5, mine.GetProperty("courses").GetArrayLength());
        Assert.Equal(15, mine.GetProperty("totalCredits").GetInt32());
        await ConfirmRefusedAsync(session, confirmed, 409, "REQUEST_CLOSED");
    }

    [Fact]
    public async Task The_registered_courses_are_shown_inside_the_scope_only()
    {
        await PrepareAsync();
        var advisor = await AdvisorAsync();
        var (student, session) = await JoinedStudentAsync(advisor);
        await RegisterAsync(session, Scenario.FifteenHours);
        var path = $"students/{student.StudentId}/enrollments?semesterId={SemesterId}";
        var stranger = await SessionAsync(LoginAsync((await AdvisorAsync()).User));

        var seen = await OkAsync(HttpMethod.Get, path, await SessionAsync(LoginAsync(advisor.User)));

        Assert.Equal(5, seen.GetProperty("courses").GetArrayLength());
        await RefusedAsync(HttpMethod.Get, path, stranger, 404, "NOT_FOUND");
        await RefusedAsync(HttpMethod.Get, "students/me/enrollments?semesterId=99999999", session, 404, "NOT_FOUND");
    }

    [Fact]
    public async Task A_broken_rule_registers_nothing_and_the_draft_stays()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var draft = await ChooseAsync(session, await StartAsync(session), Scenario.Courses[0].CourseId);

        var problem = await ConfirmRefusedAsync(session, draft, 422, "RULE_VIOLATION");

        Assert.Equal(["CREDIT_MIN"], Fails(problem.GetProperty("errors")));
        Assert.Empty(await EnrollmentsAsync(student));
        Assert.Equal(draft.GetRawText(), (await StartAsync(session)).GetRawText());
    }

    [Fact]
    public async Task An_empty_request_is_not_confirmed()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();

        var problem = await ConfirmRefusedAsync(session, await StartAsync(session), 422, "RULE_VIOLATION");

        Assert.Equal(["EMPTY_REQUEST"], Fails(problem.GetProperty("errors")));
    }

    [Fact]
    public async Task A_full_course_answers_with_a_conflict()
    {
        await PrepareAsync();
        var (_, first) = await JoinedStudentAsync();
        var (student, second) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.OfferAsync(s.Courses[0], capacity: 1));
        var late = await ChooseAsync(second, await StartAsync(second), Scenario.FifteenHours);
        await RegisterAsync(first, Scenario.FifteenHours);

        var problem = await ConfirmRefusedAsync(second, late, 409, "CAPACITY");

        Assert.Contains(Scenario.Courses[0].CourseCode, problem.GetProperty("title").GetString());
        Assert.Empty(await EnrollmentsAsync(student));
    }

    [Fact]
    [Trait("Gate", "T08")]
    public async Task Many_students_compete_for_the_last_seat_and_one_gets_it()
    {
        await PrepareAsync();
        await ArrangeAsync(s => s.OfferAsync(s.Courses[0], capacity: 1));
        var rivals = new List<(Session Session, JsonElement Draft)>();
        for (var i = 0; i < 6; i++)
        {
            var (_, session) = await JoinedStudentAsync();
            // Different orders of the same courses, so that a deadlock would show up too.
            int[] courses = i % 2 == 0 ? Scenario.FifteenHours : [.. Scenario.FifteenHours.Reverse()];
            rivals.Add((session, await ChooseAsync(session, await StartAsync(session), courses)));
        }

        var answers = await Task.WhenAll(rivals.Select(r => SendAsync(
            HttpMethod.Post, Path(r.Draft, "confirm"), r.Session.AccessToken, new { rowVersion = Version(r.Draft) })));

        Assert.Equal([200, 409, 409, 409, 409, 409], answers.Select(a => (int)a.StatusCode).Order());
        var seats = await DbAsync(db => db.Enrollments.CountAsync(
            e => e.SemesterId == SemesterId && e.CourseId == Scenario.Courses[0].CourseId, Token));
        Assert.Equal(1, seats);
    }

    [Fact]
    [Trait("Gate", "T08")]
    public async Task Two_confirms_of_one_request_register_it_once()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var draft = await ChooseAsync(session, await StartAsync(session), Scenario.FifteenHours);

        var answers = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => SendAsync(
            HttpMethod.Post, Path(draft, "confirm"), session.AccessToken, new { rowVersion = Version(draft) })));

        Assert.Equal([200, 409], answers.Select(a => (int)a.StatusCode).Order());
        Assert.Equal(5, (await EnrollmentsAsync(student)).Count);
    }

    [Fact]
    public async Task In_the_add_drop_week_the_list_replaces_the_courses()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        await RegisterAsync(session, Scenario.FifteenHours);
        await ArrangeAsync(s => s.MoveToPeriodAsync(PeriodType.AddDrop));
        var (dropped, added) = (Scenario.Courses[0].CourseId, Scenario.Courses[5].CourseId);

        var draft = await StartAsync(session);
        Assert.Equal(Scenario.FifteenHours.Order(), Items(draft));
        await ConfirmAsync(session, await ChooseAsync(
            session, draft, [.. Scenario.FifteenHours.Except([dropped]), added]));

        var rows = (await EnrollmentsAsync(student)).ToDictionary(e => e.CourseId, e => e.Status);
        Assert.Equal((EnrollmentStatus.Dropped, EnrollmentStatus.Registered), (rows[dropped], rows[added]));
        Assert.Equal(5, rows.Count(r => r.Value == EnrollmentStatus.Registered));

        // The dropped course comes back on the same row.
        await RegisterAsync(session, Scenario.FifteenHours);
        rows = (await EnrollmentsAsync(student)).ToDictionary(e => e.CourseId, e => e.Status);
        Assert.Equal((EnrollmentStatus.Registered, EnrollmentStatus.Dropped), (rows[dropped], rows[added]));
    }

    [Fact]
    public async Task Changing_nothing_in_the_add_drop_week_keeps_the_courses()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        await RegisterAsync(session, Scenario.FifteenHours);
        await ArrangeAsync(s => s.MoveToPeriodAsync(PeriodType.AddDrop));

        await ConfirmAsync(session, await StartAsync(session));

        Assert.All(await EnrollmentsAsync(student), e => Assert.Equal(EnrollmentStatus.Registered, e.Status));
    }
}

[Trait("Task", "T08.5")]
public sealed class RegistrationOverrideApiTests(SqlServerFixture sql) : RegistrationRequestTest(sql)
{
    private int[] TwentyOneHours => [.. Scenario.Courses.Select(c => c.CourseId), .. Scenario.Choices.Take(1).Select(c => c.CourseId)];

    [Fact]
    public async Task Extra_hours_need_the_exception_and_use_it_once()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var draft = await ChooseAsync(session, await StartAsync(session), TwentyOneHours);
        Assert.Equal(["CREDIT_MAX"], Fails(Results(draft)));
        var overrideId = await GrantAsync(student, RegistrationRuleCodes.CreditMax);

        await ConfirmAsync(session, draft);

        Assert.All(await EnrollmentsAsync(student), e => Assert.Equal(
            (EnrollmentMode.Override, (int?)overrideId), (e.RegistrationMode, e.OverrideId)));
        var (status, audit) = await DbAsync(async db => (
            (await db.RuleOverrides.SingleAsync(o => o.OverrideId == overrideId, Token)).Status,
            await db.AuditLogs.SingleAsync(
                a => a.AffectedUserId == student.UserId && a.Action == "OVERRIDE_USED", Token)));
        Assert.Equal(OverrideStatus.Used, status);
        Assert.Equal("قرار مجلس 7", audit.Reason);
    }

    [Fact]
    public async Task An_exception_that_is_not_needed_stays_unused()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var overrideId = await GrantAsync(student, RegistrationRuleCodes.CreditMax);

        await RegisterAsync(session, Scenario.FifteenHours);

        Assert.All(await EnrollmentsAsync(student), e => Assert.Equal(EnrollmentMode.Self, e.RegistrationMode));
        Assert.Equal(OverrideStatus.Active, await DbAsync(async db =>
            (await db.RuleOverrides.SingleAsync(o => o.OverrideId == overrideId, Token)).Status));
    }

    [Fact]
    public async Task A_course_beside_its_prerequisite_names_the_exception_alone()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.RequireAsync(s.Courses[1], s.Courses[0]));
        var draft = await ChooseAsync(session, await StartAsync(session), Scenario.FifteenHours);
        Assert.NotEmpty(Fails(Results(draft)));
        var overrideId = await GrantAsync(student, RegistrationRuleCodes.PrereqSameTerm);

        await ConfirmAsync(session, draft);

        var row = Assert.Single(await EnrollmentsAsync(student), e => e.RegistrationMode == EnrollmentMode.Override);
        Assert.Equal((Scenario.Courses[1].CourseId, (int?)overrideId), (row.CourseId, row.OverrideId));
    }
}

[Trait("Task", "T08.6")]
public sealed class AssistedRegistrationApiTests(SqlServerFixture sql) : RegistrationRequestTest(sql)
{
    private const string Reason = "الطالب في المستشفى";

    [Fact]
    public async Task The_advisor_registers_for_the_student_with_a_reason()
    {
        await PrepareAsync();
        var advisor = await AdvisorAsync();
        var (student, _) = await JoinedStudentAsync(advisor);
        var session = await SessionAsync(LoginAsync(advisor.User));

        var draft = await StartAsync(session, student, Reason);
        Assert.Equal("Assisted", draft.GetProperty("mode").GetString());
        await ConfirmAsync(session, await ChooseAsync(session, draft, Scenario.FifteenHours));

        Assert.All(await EnrollmentsAsync(student), e => Assert.Equal(
            (EnrollmentMode.Assisted, advisor.UserId), (e.RegistrationMode, e.RegisteredByUserId)));
        var (audit, notification) = await DbAsync(async db => (
            await db.AuditLogs.Where(a => a.AffectedUserId == student.UserId
                && a.ActionCategory == Domain.Auditing.AuditCategory.OnBehalf).ToListAsync(Token),
            await db.Notifications.SingleAsync(n => n.UserId == student.UserId, Token)));
        Assert.All(audit, a => Assert.Equal((advisor.UserId, Reason), (a.UserId, a.Reason)));
        Assert.Equal(["REGISTRATION_STARTED", "REGISTRATION_CONFIRMED"], audit.OrderBy(a => a.AuditLogId).Select(a => a.Action));
        Assert.Equal("REGISTRATION_CONFIRMED", notification.Type);
    }

    [Fact]
    public async Task The_reason_and_the_student_are_required()
    {
        await PrepareAsync();
        var advisor = await AdvisorAsync();
        var (student, _) = await JoinedStudentAsync(advisor);
        var session = await SessionAsync(LoginAsync(advisor.User));

        foreach (var (body, field) in new (object, string)[]
                 {
                     (new { studentId = student.StudentId, semesterId = SemesterId }, "reason"),
                     (new { semesterId = SemesterId, reason = Reason }, "studentId"),
                 })
        {
            var problem = await RefusedAsync(HttpMethod.Post, Requests, session, 400, "INVALID_REQUEST", body);
            Assert.Equal(field, problem.GetProperty("errors")[0].GetProperty("field").GetString());
        }
    }

    [Fact]
    public async Task Only_the_current_advisor_registers_for_the_student()
    {
        await PrepareAsync();
        var (student, _) = await JoinedStudentAsync();
        var body = new { studentId = student.StudentId, semesterId = SemesterId, reason = Reason };

        foreach (var user in new[] { (await AdvisorAsync()).User, await StaffAsync(RoleName.Admin) })
        {
            await RefusedAsync(
                HttpMethod.Post, Requests, await SessionAsync(LoginAsync(user)), 404, "NOT_FOUND", body);
        }
    }

    [Fact]
    public async Task Whoever_starts_again_holds_the_draft()
    {
        await PrepareAsync();
        var advisor = await AdvisorAsync();
        var (student, own) = await JoinedStudentAsync(advisor);
        var assisting = await SessionAsync(LoginAsync(advisor.User));
        var draft = await ChooseAsync(own, await StartAsync(own), Scenario.FifteenHours);

        var taken = await StartAsync(assisting, student, Reason);

        Assert.Equal((Path(draft), "Assisted"), (Path(taken), taken.GetProperty("mode").GetString()));
        Assert.Equal(Items(draft), Items(taken));
        await ConfirmRefusedAsync(own, taken, 409, "DRAFT_HELD_BY_OTHER");
        Assert.Equal("Self", (await StartAsync(own)).GetProperty("mode").GetString());
        await ConfirmRefusedAsync(assisting, taken, 409, "DRAFT_HELD_BY_OTHER");
    }
}
