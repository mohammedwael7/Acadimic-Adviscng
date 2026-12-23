using AcademicAdvising.Api.ErrorHandling;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;

namespace AcademicAdvising.Api.Auth;

/// <summary>Marks what a user with a temporary password may still do.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AllowBeforePasswordChangeAttribute : Attribute;

/// <summary>
/// Refuses everything else until the temporary password is changed. The person who created the account knows that
/// password, so until then nobody can say who is really signed in.
/// </summary>
public sealed class PasswordChangeMiddleware(RequestDelegate next)
{
    private static readonly Error Refused =
        Error.Forbidden("يجب تغيير كلمة المرور المؤقتة أولًا", "PASSWORD_CHANGE_REQUIRED");

    public Task InvokeAsync(HttpContext context) =>
        context.User.HasClaim(c => c.Type == TokenClaims.MustChangePassword)
        && context.GetEndpoint() is { Metadata: var metadata }
        && metadata.GetMetadata<IAllowAnonymous>() is null
        && metadata.GetMetadata<AllowBeforePasswordChangeAttribute>() is null
            ? ApiProblem.WriteAsync(context, ApiProblem.From(context, Refused))
            : next(context);
}
