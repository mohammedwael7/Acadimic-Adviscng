using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Domain.Identity;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Advising;

/// <summary>Advisor notes. There is no edit and no delete on purpose: a correction is a new note.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/notes")]
[Authorize(Roles = $"{nameof(RoleName.Student)},{Advisor}")]
public sealed class NotesController : ApiControllerBase
{
    private const string Advisor = nameof(RoleName.AcademicAdvisor);

    /// <summary>A student sees the shared notes only. The current advisor sees all notes about the student.</summary>
    [HttpGet]
    public async Task<ActionResult<AdvisingPage<NoteView>>> List(
        [FromQuery] ListNotes query, [FromServices] IQueryHandler<ListNotes, AdvisingPage<NoteView>> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Advisor)]
    [ProducesResponseType<AddedNote>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddedNote>> Add(
        AddNote command, [FromServices] ICommandHandler<AddNote, AddedNote> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : Problem(result.Error!);
    }
}
