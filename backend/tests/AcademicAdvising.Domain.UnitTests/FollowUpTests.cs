using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Risk;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T03.10")]
public class RiskTests
{
    private static readonly RiskDetectionRun Run = new(RunTrigger.Manual, 1, Now);

    private static AcademicRisk NewRisk() => new(1, 1, RiskType.LowCgpa, Finding(RiskSeverity.Medium), Run, Now);

    private static RiskFinding Finding(RiskSeverity severity) => new(severity, "سبب");

    [Fact]
    public void Seeing_the_same_risk_again_changes_new_to_ongoing_once()
    {
        var risk = NewRisk();

        Assert.True(risk.Observe(Finding(RiskSeverity.Medium), Run));
        Assert.False(risk.Observe(Finding(RiskSeverity.Medium), Run));
        Assert.Equal((RiskStatus.Ongoing, 3), (risk.Status, risk.OccurrenceCount));
    }

    [Fact]
    public void A_worse_finding_escalates_the_risk()
    {
        var risk = NewRisk();

        Assert.True(risk.Observe(Finding(RiskSeverity.High), Run));
        Assert.Equal((RiskStatus.Escalated, RiskSeverity.High), (risk.Status, risk.Severity));
    }

    [Fact]
    public void A_resolved_risk_is_final()
    {
        var risk = NewRisk();
        risk.Resolve(Run, Now);

        Assert.False(risk.IsOpen);
        AssertRefused("INVALID_STATE", () => risk.Observe(Finding(RiskSeverity.Low), Run));
        AssertRefused("INVALID_STATE", () => risk.Resolve(Run, Now));
    }

    [Fact]
    public void A_run_finishes_once()
    {
        var run = new RiskDetectionRun(RunTrigger.Scheduled, 1, Now);
        run.Finish(10, 2, 1, Now);

        AssertRefused("INVALID_STATE", () => run.Finish(10, 2, 1, Now));
    }

    [Fact]
    public void A_low_cgpa_warning_records_the_cgpa() => AssertRefused("INVALID_VALUE",
        () => new AcademicWarning(1, 1, 1, WarningReason.LowCgpa, null, Now));

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Warnings_are_numbered_1_or_2(byte number) => AssertRefused("INVALID_VALUE",
        () => new AcademicWarning(1, 1, number, WarningReason.LowCgpa, 0.9m, Now));

    [Fact]
    public void Cancelling_a_warning_needs_a_note_and_happens_once()
    {
        var warning = new AcademicWarning(1, 1, 1, WarningReason.LowCgpa, 0.9m, Now);
        AssertRefused("INVALID_VALUE", () => warning.Cancel(""));
        Assert.Equal(WarningStatus.Active, warning.Status);

        warning.Cancel("خطأ في الإصدار");

        AssertRefused("INVALID_STATE", () => warning.Resolve(2, Now));
    }
}

[Trait("Task", "T03.10")]
public class ImprovementPlanTests
{
    private static ImprovementPlan NewPlan() => new(1, 1, "هدف", Today, warningId: 1);

    private static void Change(ImprovementPlan plan, int course, int semester, PlanChange change) =>
        plan.AddCourseChange(ImprovementAction.RepeatCourse, "سبب", course, semester, change, maxPerChange: 2);

    [Fact]
    public void A_plan_is_linked_to_a_risk_or_a_warning() =>
        AssertRefused("PLAN_NEEDS_CAUSE", () => new ImprovementPlan(1, 1, "هدف", Today));

    [Fact]
    public void The_limit_counts_each_semester_and_each_kind_of_change_alone()
    {
        var plan = NewPlan();
        Change(plan, 10, 1, PlanChange.Added);
        Change(plan, 11, 1, PlanChange.Added);
        AssertRefused("PLAN_CHANGE_LIMIT", () => Change(plan, 12, 1, PlanChange.Added));

        Change(plan, 12, 1, PlanChange.Removed);
        Change(plan, 12, 2, PlanChange.Added);

        Assert.Equal(4, plan.Items.Count);
    }

    [Fact]
    public void A_course_is_not_added_and_removed_in_one_semester()
    {
        var plan = NewPlan();
        Change(plan, 10, 1, PlanChange.Added);

        AssertRefused("DUPLICATE_CHANGE", () => Change(plan, 10, 1, PlanChange.Removed));
    }

    [Fact]
    public void A_closed_plan_is_final_and_records_its_outcome()
    {
        var plan = NewPlan();
        AssertRefused("INVALID_VALUE", () => plan.Complete("", Now));
        plan.Complete("تحسن المعدل", Now);

        Assert.Equal(Now, plan.ClosedAt);
        AssertRefused("INVALID_STATE", () => plan.AddStep(ImprovementAction.Other, "سبب"));
        AssertRefused("INVALID_STATE", () => plan.Cancel("سبب", Now));
    }
}

[Trait("Task", "T03.11")]
public class AdvisingTests
{
    private static AdvisingMeeting NewMeeting() => new(1, 1, 1, "موضوع");

    [Fact]
    public void The_advisor_sets_the_time_and_can_move_it()
    {
        var meeting = NewMeeting();
        meeting.Schedule(Now.AddDays(1), "مكتب", Now);
        meeting.Schedule(Now.AddDays(2), "مكتب", Now);

        Assert.Equal((MeetingStatus.Scheduled, Now.AddDays(2)), (meeting.Status, meeting.ScheduledAt));
    }

    [Fact]
    [Trait("Task", "T26.1")]
    public void Moving_a_meeting_keeps_its_mode_unless_a_new_one_is_given()
    {
        var meeting = NewMeeting();
        meeting.Schedule(Now.AddDays(1), "مكتب", Now, MeetingMode.InPerson);
        meeting.Schedule(Now.AddDays(2), "مكتب", Now);
        Assert.Equal(MeetingMode.InPerson, meeting.MeetingMode);

        meeting.Schedule(Now.AddDays(2), "https://meet.test/x", Now, MeetingMode.Online);

        Assert.Equal(MeetingMode.Online, meeting.MeetingMode);
    }

    [Fact]
    [Trait("Task", "T26.1")]
    public void A_meeting_is_open_until_it_is_cancelled()
    {
        var meeting = NewMeeting();
        Assert.True(meeting.IsOpen);
        meeting.Schedule(Now.AddDays(1), "مكتب", Now);
        Assert.True(meeting.IsOpen);

        meeting.Cancel("سبب");

        Assert.False(meeting.IsOpen);
    }

    [Fact]
    public void A_meeting_is_not_scheduled_in_the_past() =>
        AssertRefused("INVALID_VALUE", () => NewMeeting().Schedule(Now, "مكتب", Now));

    [Fact]
    public void Refusing_a_meeting_needs_a_reason()
    {
        var meeting = NewMeeting();
        AssertRefused("INVALID_VALUE", () => meeting.Cancel(" "));
        Assert.Equal(MeetingStatus.Requested, meeting.Status);

        meeting.Cancel("المرشد غير متاح");

        AssertRefused("INVALID_STATE", () => meeting.Schedule(Now.AddDays(1), "مكتب", Now));
    }

    [Fact]
    public void A_meeting_ends_only_after_it_starts()
    {
        var meeting = NewMeeting();
        AssertRefused("INVALID_STATE", () => meeting.Complete(Now));
        meeting.Schedule(Now.AddDays(1), "مكتب", Now);
        AssertRefused("INVALID_STATE", () => meeting.MarkNoShow(Now));

        meeting.Complete(Now.AddDays(1));

        Assert.Equal(MeetingStatus.Completed, meeting.Status);
        AssertRefused("INVALID_STATE", () => meeting.MarkNoShow(Now.AddDays(1)));
    }
}

[Trait("Task", "T03.11")]
public class RecommendationTests
{
    [Fact]
    public void A_course_is_recommended_once_and_an_old_set_is_final()
    {
        var set = new CourseRecommendationSet(1, 1, Now);
        set.AddItem(10, RecommendationKind.Mandatory, 1, "PLAN");
        AssertRefused("DUPLICATE", () => set.AddItem(10, RecommendationKind.Retake, 2, "FAILED"));

        set.Supersede();

        AssertRefused("INVALID_STATE", () => set.AddItem(11, RecommendationKind.Mandatory, 1, "PLAN"));
        AssertRefused("INVALID_STATE", set.Cancel);
    }
}

[Trait("Task", "T03.11")]
public class NotificationTests
{
    private static readonly NotificationContent Content = new("RISK_NEW", NotificationCategory.Risk, "عنوان", "نص");

    [Fact]
    public void A_failed_email_can_be_sent_again_but_a_sent_one_cannot()
    {
        var email = Notification.ByEmail(1, "a@test.edu", Content);
        Assert.Equal(DeliveryStatus.Pending, email.DeliveryStatus);
        email.MarkFailed("timeout", Now);
        email.MarkSent(Now.AddMinutes(1));

        Assert.Equal((DeliveryStatus.Sent, 2, null), (email.DeliveryStatus, email.AttemptCount, email.FailureReason));
        AssertRefused("INVALID_STATE", () => email.MarkSent(Now));
    }

    [Fact]
    public void Only_an_in_app_notification_is_read_and_the_first_time_is_kept()
    {
        var inApp = Notification.InApp(1, Content, Now);
        inApp.MarkRead(Now);
        inApp.MarkRead(Now.AddDays(1));

        Assert.Equal(Now, inApp.ReadAt);
        AssertRefused("INVALID_STATE", () => Notification.ByEmail(1, "a@test.edu", Content).MarkRead(Now));
    }

    [Fact]
    public void A_skipped_email_says_why() =>
        AssertRefused("INVALID_VALUE", () => Notification.SkippedEmail(1, Content, ""));
}

[Trait("Task", "T03.11")]
public class AuditTests
{
    private static AuditLog New(AuditCategory category, string? reason = null, string? newValues = null) =>
        new(1, "Update", "Students", "1", category, Now, reason: reason, newValues: newValues);

    [Theory]
    [InlineData(AuditCategory.Override)]
    [InlineData(AuditCategory.OnBehalf)]
    public void Acting_outside_the_normal_path_needs_a_reason(AuditCategory category)
    {
        AssertRefused("AUDIT_REASON_REQUIRED", () => New(category));
        Assert.Equal("سبب", New(category, "سبب").Reason);
    }

    [Fact]
    public void Saved_values_are_json()
    {
        AssertRefused("INVALID_VALUE", () => New(AuditCategory.Admin, newValues: "{oops"));
        Assert.Equal("""{"a":1}""", New(AuditCategory.Admin, newValues: """{"a":1}""").NewValues);
    }
}
