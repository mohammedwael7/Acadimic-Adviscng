using System.Net.Mail;
using FluentValidation;

namespace AcademicAdvising.Application.Common.Validation;

/// <summary>What a person may enter as contact data. An empty field is allowed, because it removes the old value.</summary>
internal static class ContactRules
{
    public static void PhoneNumber<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(20).Matches(@"^\s*(\+?[0-9]+)?\s*$").WithName("رقم التواصل");

    public static void AlternateEmail<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(256).Must(BeAnAddress).WithName("البريد البديل")
            .WithMessage("أدخل بريدًا إلكترونيًا صحيحًا");

    private static bool BeAnAddress(string? email) => string.IsNullOrWhiteSpace(email)
        || (MailAddress.TryCreate(email.Trim(), out var parsed) && parsed.Address == email.Trim());
}
