using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Domain.Registration;

namespace AcademicAdvising.Application.Tests.Common;

[Trait("Task", "T02.4")]
public class ResultTests
{
    [Fact]
    public void A_success_carries_its_value()
    {
        Result<int> result = 7;

        Assert.True(result.IsSuccess);
        Assert.Equal(7, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void A_failure_has_no_value_to_read()
    {
        Result<int> result = Error.NotFound();

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void A_broken_rule_keeps_its_code_and_severity()
    {
        var error = Error.RuleViolation("لا يمكن تأكيد التسجيل",
            [new RuleViolation("CREDIT_MAX", ValidationSeverity.Fail, "العبء أعلى من الحد")]);

        var violation = Assert.Single(error.Violations);
        Assert.Equal(("CREDIT_MAX", ValidationSeverity.Fail), (violation.RuleCode, violation.Severity));
    }

    [Fact]
    public void A_rule_error_names_at_least_one_rule() =>
        Assert.Throws<ArgumentException>(() => Error.RuleViolation("خطأ", []));
}
