using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Students;
using AcademicAdvising.Domain.Identity;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Students;

/// <summary>
/// One student's file. <c>student</c> is an id or "me". The student and the current advisor use the same routes,
/// and everybody else gets 404. No answer contains a result that is not published.
/// </summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/students/{student}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentRecordsController : ApiControllerBase
{
    /// <summary>The first page: figures, registration, risks, the next meeting and the latest notifications.</summary>
    [HttpGet("dashboard")]
    public async Task<ActionResult<StudentDashboard>> Dashboard(
        string student, [FromServices] IQueryHandler<GetStudentDashboard, StudentDashboard> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(student), cancellationToken));

    /// <summary>The personal and academic data, with the progress towards graduation.</summary>
    [HttpGet("profile")]
    public async Task<ActionResult<StudentProfile>> Profile(
        string student, [FromServices] IQueryHandler<GetProfile, StudentProfile> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(student), cancellationToken));

    /// <summary>The progress towards graduation by requirement category.</summary>
    [HttpGet("progress")]
    public async Task<ActionResult<StudentProgress>> Progress(
        string student, [FromServices] IQueryHandler<GetProgress, StudentProgress> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(student), cancellationToken));

    /// <summary>Every semester and attempt, with the published grades and averages.</summary>
    [HttpGet("transcript")]
    public async Task<ActionResult<Transcript>> Transcript(
        string student, [FromServices] IQueryHandler<GetTranscript, Transcript> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(student), cancellationToken));

    /// <summary>The student's plans with the state of each course.</summary>
    [HttpGet("study-plan")]
    public async Task<ActionResult<StudentStudyPlans>> StudyPlan(
        string student, [FromServices] IQueryHandler<GetStudentStudyPlan, StudentStudyPlans> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(student), cancellationToken));

    /// <summary>The current advisor and the office hours.</summary>
    [HttpGet("advisor")]
    public async Task<ActionResult<AdvisorCard>> Advisor(
        string student, [FromServices] IQueryHandler<GetStudentAdvisor, AdvisorCard> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(student), cancellationToken));

    /// <summary>
    /// Replaces the phone number and the alternate email. Only for the signed-in student: the advisor reads them.
    /// </summary>
    [HttpPut("/api/v{version:apiVersion}/students/me/contact")]
    [Authorize(Roles = nameof(RoleName.Student))]
    public async Task<ActionResult<StudentContact>> SaveContact(
        SaveStudentContact command, [FromServices] ICommandHandler<SaveStudentContact, StudentContact> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));
}
