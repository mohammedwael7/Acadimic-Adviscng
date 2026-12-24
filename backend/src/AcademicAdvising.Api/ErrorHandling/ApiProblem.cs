using System.Diagnostics;
using AcademicAdvising.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using JsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace AcademicAdvising.Api.ErrorHandling;

/// <summary>
/// The one shape of every error: type, title (Arabic), status, traceId, code, and errors when there are details.
/// </summary>
public static class ApiProblem
{
    private const string CodeKey = "code";

    private static readonly Dictionary<int, (string Code, string Title)> Defaults = new()
    {
        [400] = ("INVALID_REQUEST", "الطلب غير صحيح"),
        [401] = ("UNAUTHENTICATED", "يجب تسجيل الدخول أولًا"),
        [403] = ("FORBIDDEN", "غير مصرح لك بهذا الإجراء"),
        [404] = ("NOT_FOUND", "غير موجود"),
        [405] = ("METHOD_NOT_ALLOWED", "العملية غير متاحة على هذا العنوان"),
        [415] = ("UNSUPPORTED_MEDIA_TYPE", "صيغة البيانات غير مدعومة"),
        [422] = ("RULE_VIOLATION", "العملية غير مسموح بها حسب القواعد"),
        [429] = ("TOO_MANY_REQUESTS", "محاولات كثيرة. انتظر قليلًا ثم حاول مرة أخرى"),
        [500] = ("INTERNAL_ERROR", "حدث خطأ داخلي. حاول مرة أخرى لاحقًا"),
    };

    public static ProblemDetails From(HttpContext context, Error error)
    {
        var problem = Create(context, StatusOf(error.Type), error.Code, error.Message);
        if (error.Fields.Count > 0)
        {
            problem.Extensions["errors"] = error.Fields;
        }
        else if (error.Violations.Count > 0)
        {
            problem.Extensions["errors"] = error.Violations;
        }

        return problem;
    }

    public static ProblemDetails From(HttpContext context, int status, string? code = null)
    {
        var (defaultCode, title) = Defaults.GetValueOrDefault(status, ($"HTTP_{status}", "تعذر تنفيذ الطلب"));
        return Create(context, status, code ?? defaultCode, title);
    }

    /// <summary>Gives the problems that ASP.NET Core writes by itself the same shape.</summary>
    public static void Unify(HttpContext context, ProblemDetails problem)
    {
        if (problem.Extensions.ContainsKey(CodeKey))
        {
            return;
        }

        var unified = From(context, problem.Status ?? context.Response.StatusCode);
        (problem.Type, problem.Title, problem.Status, problem.Detail) =
            (unified.Type, unified.Title, unified.Status, null);
        problem.Extensions.Clear();
        foreach (var (key, value) in unified.Extensions)
        {
            problem.Extensions[key] = value;
        }
    }

    public static Task WriteAsync(HttpContext context, ProblemDetails problem)
    {
        context.Response.StatusCode = problem.Status!.Value;
        var json = context.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        return context.Response.WriteAsJsonAsync(
            problem, json, "application/problem+json", context.RequestAborted);
    }

    private static ProblemDetails Create(HttpContext context, int status, string code, string title) => new()
    {
        Type = $"https://httpstatuses.io/{status}",
        Title = title,
        Status = status,
        Extensions =
        {
            ["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier,
            [CodeKey] = code,
        },
    };

    private static int StatusOf(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.RuleViolation => StatusCodes.Status422UnprocessableEntity,
        ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };
}
