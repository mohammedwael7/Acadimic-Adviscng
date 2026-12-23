using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Registration;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Registration;

/// <summary>The registration of one student: "me" for the student, or an id for the current advisor.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/students/{student}")]
public sealed class StudentRegistrationController : ApiControllerBase
{
    /// <summary>The courses of the plan, and why each of the others cannot be taken now.</summary>
    [HttpGet("eligible-courses")]
    public async Task<ActionResult<EligibleCoursesView>> EligibleCourses(
        string student, int? semesterId, [FromServices] IQueryHandler<GetEligibleCourses, EligibleCoursesView> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(student, semesterId), cancellationToken));

    /// <summary>The courses the student is registered in, without results.</summary>
    [HttpGet("enrollments")]
    public async Task<ActionResult<SemesterCoursesView>> Enrollments(
        string student, int? semesterId, [FromServices] IQueryHandler<GetSemesterCourses, SemesterCoursesView> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(student, semesterId), cancellationToken));
}
