using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Advising;
using FluentValidation;

namespace AcademicAdvising.Application.Advising;

/// <summary>A note about a student, inside a meeting or outside one. Without a choice it stays private.</summary>
public sealed record AddNote(int? StudentId, string? NoteText, bool IsVisibleToStudent = false, int? MeetingId = null);

public sealed record AddedNote(int NoteId);

/// <param name="StudentId">"me" for a student, or one student of the advisor.</param>
/// <param name="MeetingId">Optional.</param>
/// <param name="Page">Starts at 1.</param>
/// <param name="PageSize">Up to 100.</param>
public sealed record ListNotes(
    string? StudentId = null, int? MeetingId = null, int Page = 1,
    int PageSize = PagingRules.DefaultPageSize) : IPagedRequest;

internal sealed class AddNoteValidator : AbstractValidator<AddNote>
{
    public AddNoteValidator()
    {
        RuleFor(r => r.StudentId).NotNull().WithName("الطالب");

        // The column has no limit. This one only keeps a single request from filling the database.
        RuleFor(r => r.NoteText).NotEmpty().MaximumLength(4000).WithName("نص الملاحظة");
    }
}

internal sealed class ListNotesValidator : AbstractValidator<ListNotes>
{
    public ListNotesValidator() => this.CheckPaging();
}

internal sealed class AddNoteHandler(
    MeetingAccess access, IStudentScope scope, IMeetingRepository meetings, IAdvisingNoteRepository notes,
    IUnitOfWork unitOfWork) : ICommandHandler<AddNote, AddedNote>
{
    public async Task<Result<AddedNote>> HandleAsync(AddNote request, CancellationToken cancellationToken)
    {
        var student = await scope.ResolveAsync(request.StudentId!.Value.ToString(), cancellationToken);
        if (!student.IsSuccess)
        {
            return student.Error!;
        }

        if (access.IsStudent
            || await meetings.GetCurrentSidesAsync(student.Value, cancellationToken) is not { } sides)
        {
            return Error.NotFound();
        }

        if (request.MeetingId is { } meetingId
            && (await meetings.FindAsync(meetingId, cancellationToken) is not { } found
                || found.Meeting.StudentId != student.Value || found.Meeting.AdvisorId != sides.AdvisorId))
        {
            return Error.Validation([new("meetingId", "اللقاء غير موجود لهذا الطالب")]);
        }

        var note = new AdvisingNote(
            student.Value, sides.AdvisorId, request.NoteText!, request.IsVisibleToStudent, request.MeetingId);
        notes.Add(note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new AddedNote(note.NoteId);
    }
}

internal sealed class ListNotesHandler(MeetingAccess access, IStudentScope scope, IAdvisingNoteRepository notes)
    : IQueryHandler<ListNotes, AdvisingPage<NoteView>>
{
    public async Task<Result<AdvisingPage<NoteView>>> HandleAsync(
        ListNotes request, CancellationToken cancellationToken)
    {
        var student = await scope.ResolveAsync(request.StudentId ?? "me", cancellationToken);
        return student.IsSuccess
            ? await notes.ListAsync(new(student.Value, VisibleToStudentOnly: access.IsStudent, request.MeetingId),
                request.Page, request.PageSize, cancellationToken)
            : student.Error!;
    }
}
