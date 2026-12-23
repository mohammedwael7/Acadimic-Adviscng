using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Registration;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T03.07")]
public class AcademicPolicyTests
{
    private static RuleOverride NewOverride(DateTime? expiresAt = null) =>
        new(1, 1, AcademicRuleCodes.MaxCreditLoad, "سبب", "قرار 1", 1, Now, expiresAt);

    [Theory]
    [InlineData(RuleValueType.Int, "1.5")]
    [InlineData(RuleValueType.Decimal, "1,5")]
    [InlineData(RuleValueType.Bool, "نعم")]
    public void A_rule_value_must_match_its_type(RuleValueType type, string value) =>
        AssertRefused("INVALID_VALUE", () => new AcademicRule("CODE", type, value, isOfficial: false));

    [Fact]
    public void An_official_rule_names_its_article() =>
        AssertRefused("INVALID_VALUE", () => new AcademicRule("CODE", RuleValueType.Int, "14", isOfficial: true));

    [Fact]
    public void A_rule_is_read_as_its_own_type_only()
    {
        var rule = new AcademicRule("CODE", RuleValueType.Decimal, "1.0", isOfficial: true, "المادة 14");

        Assert.Equal(1.0m, rule.AsDecimal());
        AssertRefused("INVALID_VALUE", () => rule.AsInt());
    }

    [Fact]
    public void An_override_works_once()
    {
        var granted = NewOverride();
        granted.Use(Now);

        Assert.False(granted.IsUsableAt(Now));
        AssertRefused("INVALID_STATE", () => granted.Use(Now));
        AssertRefused("INVALID_STATE", granted.Revoke);
    }

    [Fact]
    public void A_revoked_or_expired_override_does_not_work()
    {
        var revoked = NewOverride();
        revoked.Revoke();
        var expiring = NewOverride(Now.AddDays(1));

        AssertRefused("INVALID_STATE", () => revoked.Use(Now));
        AssertRefused("INVALID_STATE", () => expiring.Expire(Now));
        AssertRefused("INVALID_STATE", () => expiring.Use(Now.AddDays(1)));
        expiring.Expire(Now.AddDays(1));
        Assert.Equal(OverrideStatus.Expired, expiring.Status);
    }

    [Fact]
    public void An_override_names_its_decision() =>
        AssertRefused("INVALID_VALUE", () => new RuleOverride(1, 1, "CODE", "سبب", " ", 1, Now));
}

[Trait("Task", "T03.08")]
public class RegistrationRequestTests
{
    private static RegistrationRequest NewDraft() => RegistrationRequest.StartSelf(1, 1, 1, 1);

    private static RegistrationValidationResult Result(ValidationSeverity severity) =>
        new("CREDIT_MIN", severity, "رسالة", Now);

    private static RegistrationRequest Validated(ValidationSeverity severity)
    {
        var request = NewDraft();
        request.AddCourse(10);
        request.RecordValidation([Result(severity)]);
        return request;
    }

    [Fact]
    public void Registering_for_a_student_needs_a_reason() =>
        AssertRefused("INVALID_VALUE", () => RegistrationRequest.StartAssisted(1, 1, 1, 2, " "));

    [Fact]
    public void A_course_is_requested_once()
    {
        var request = NewDraft();
        request.AddCourse(10);

        AssertRefused("DUPLICATE", () => request.AddCourse(10));
    }

    [Fact]
    public void Removing_a_course_that_is_not_there_is_refused() =>
        AssertRefused("ITEM_NOT_FOUND", () => NewDraft().RemoveCourse(10));

    [Fact]
    public void An_empty_request_is_not_confirmed() =>
        AssertRefused("EMPTY_REQUEST", () => NewDraft().Confirm(0, null, Now));

    [Fact]
    public void A_broken_rule_blocks_confirmation() =>
        AssertRefused("RULES_FAILED", () => Validated(ValidationSeverity.Fail).Confirm(12, 2m, Now));

    [Fact]
    public void A_request_that_was_never_validated_is_not_confirmed()
    {
        var request = NewDraft();
        request.AddCourse(10);

        AssertRefused("NOT_VALIDATED", () => request.Confirm(15, 2m, Now));
    }

    [Fact]
    public void Changing_the_courses_makes_the_old_validation_useless()
    {
        var added = Validated(ValidationSeverity.Pass);
        added.AddCourse(11);
        var removed = Validated(ValidationSeverity.Pass);
        removed.AddCourse(11);
        removed.RecordValidation([Result(ValidationSeverity.Pass)]);
        removed.RemoveCourse(11);

        AssertRefused("NOT_VALIDATED", () => added.Confirm(18, 2m, Now));
        AssertRefused("NOT_VALIDATED", () => removed.Confirm(12, 2m, Now));
    }

    [Theory]
    [InlineData(ValidationSeverity.Pass)]
    [InlineData(ValidationSeverity.Warning)]
    public void A_validated_request_is_confirmed_and_keeps_the_figures(ValidationSeverity severity)
    {
        var request = Validated(severity);
        request.Confirm(15, 2.4m, Now);

        Assert.Equal((RequestStatus.Confirmed, (byte?)15, 2.4m, Now),
            (request.Status, request.TotalCreditsAtSubmission, request.CgpaAtSubmission, request.ConfirmedAt));
    }

    [Fact]
    public void A_confirmed_or_cancelled_request_is_final()
    {
        var confirmed = Validated(ValidationSeverity.Pass);
        confirmed.Confirm(15, null, Now);
        var cancelled = Validated(ValidationSeverity.Pass);
        cancelled.Cancel();

        AssertRefused("INVALID_STATE", () => confirmed.AddCourse(11));
        AssertRefused("INVALID_STATE", () => confirmed.RemoveCourse(10));
        AssertRefused("INVALID_STATE", confirmed.Cancel);
        AssertRefused("INVALID_STATE", () => cancelled.Confirm(15, null, Now));
    }
}

[Trait("Task", "T08.6")]
public class RequestHandOverTests
{
    private static RegistrationRequest Assisted() => RegistrationRequest.StartAssisted(1, 1, 1, 20, "الطالب مسافر");

    [Fact]
    public void The_student_takes_a_draft_back_without_a_reason()
    {
        var request = Assisted();
        request.HandOver(10, null);

        Assert.Equal((RequestMode.Self, 10, null), (request.Mode, request.ActingUserId, request.AssistReason));
    }

    [Fact]
    public void Another_person_takes_a_draft_over_with_a_reason()
    {
        var request = RegistrationRequest.StartSelf(1, 1, 1, 10);
        request.HandOver(20, "الطالب مسافر");

        Assert.Equal((RequestMode.Assisted, 20, "الطالب مسافر"),
            (request.Mode, request.ActingUserId, request.AssistReason));
        AssertRefused("INVALID_VALUE", () => request.HandOver(20, " "));
    }

    [Fact]
    public void A_closed_request_is_not_handed_over()
    {
        var request = Assisted();
        request.Cancel();

        AssertRefused("INVALID_STATE", () => request.HandOver(10, null));
    }
}
