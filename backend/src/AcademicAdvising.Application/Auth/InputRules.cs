using FluentValidation;

namespace AcademicAdvising.Application.Auth;

internal static class InputRules
{
    public static IRuleBuilderOptions<T, string> IsNationalId<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().Must(value => value is null || (value.Length == 14 && value.All(char.IsAsciiDigit)))
            .WithMessage("الرقم القومي يجب أن يتكون من 14 رقمًا").WithName("الرقم القومي");
}

internal static class PasswordRules
{
    /// <summary>Hashing a very long text would let one request keep the server busy.</summary>
    public const int MaxLength = 128;
}
