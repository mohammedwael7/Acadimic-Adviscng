using AcademicAdvising.Api.ErrorHandling;
using AcademicAdvising.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Common;

/// <summary>Every controller derives from this. It turns the answer of a use case into HTTP and decides nothing.</summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<T> Respond<T>(Result<T> result) =>
        result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);

    protected ActionResult Respond(Result<Done> result) =>
        result.IsSuccess ? NoContent() : Problem(result.Error!);

    protected ActionResult Problem(Error error)
    {
        var problem = ApiProblem.From(HttpContext, error);
        return new ObjectResult(problem) { StatusCode = problem.Status };
    }
}
