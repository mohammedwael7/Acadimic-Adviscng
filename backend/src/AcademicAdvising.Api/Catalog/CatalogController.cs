using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Catalog;

/// <summary>What the college teaches. Every signed-in user can read it.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}")]
public sealed class CatalogController : ApiControllerBase
{
    [HttpGet("departments")]
    public async Task<ActionResult<ReferenceItem[]>> Departments(
        [FromServices] IQueryHandler<GetDepartments, ReferenceItem[]> handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(), cancellationToken));

    [HttpGet("divisions")]
    public async Task<ActionResult<ReferenceItem[]>> Divisions(
        [FromServices] IQueryHandler<GetDivisions, ReferenceItem[]> handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(), cancellationToken));

    /// <summary>The active programs, or only those that a division may choose.</summary>
    [HttpGet("programs")]
    public async Task<ActionResult<ProgramItem[]>> Programs(
        [FromQuery] GetPrograms query, [FromServices] IQueryHandler<GetPrograms, ProgramItem[]> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));

    /// <summary>Searches the active courses by title or code.</summary>
    [HttpGet("courses")]
    public async Task<ActionResult<Paged<CourseItem>>> Courses(
        [FromQuery] SearchCourses query, [FromServices] IQueryHandler<SearchCourses, Paged<CourseItem>> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));

    /// <summary>The courses offered in a semester.</summary>
    [HttpGet("courses/offerings")]
    public async Task<ActionResult<OfferingItem[]>> Offerings(
        [FromQuery] GetOfferings query, [FromServices] IQueryHandler<GetOfferings, OfferingItem[]> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));

    /// <summary>
    /// A course with the hours and prerequisites of the student's plan. An advisor names the student, and students
    /// get their own plan.
    /// </summary>
    [HttpGet("courses/{courseId}")]
    public async Task<ActionResult<CourseDetails>> Course(
        int courseId, [FromQuery] string? student, [FromServices] IQueryHandler<GetCourse, CourseDetails> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(courseId, student), cancellationToken));

    [HttpGet("courses/{courseId}/prerequisites")]
    public async Task<ActionResult<CoursePrerequisites>> Prerequisites(
        int courseId, [FromQuery] string? student,
        [FromServices] IQueryHandler<GetCoursePrerequisites, CoursePrerequisites> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(courseId, student), cancellationToken));

    [HttpGet("study-plans/{studyPlanId}")]
    public async Task<ActionResult<StudyPlanView>> StudyPlan(
        int studyPlanId, [FromServices] IQueryHandler<GetStudyPlan, StudyPlanView> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(studyPlanId), cancellationToken));
}
