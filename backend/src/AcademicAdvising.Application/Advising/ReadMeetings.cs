using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Advising;
using FluentValidation;

namespace AcademicAdvising.Application.Advising;

/// <param name="StudentId">Optional: "me", or one student of the advisor.</param>
/// <param name="Status">Optional.</param>
/// <param name="Page">Starts at 1.</param>
/// <param name="PageSize">Up to 100.</param>
public sealed record ListMeetings(
    string? StudentId = null, MeetingStatus? Status = null, int Page = 1,
    int PageSize = PagingRules.DefaultPageSize) : IPagedRequest;

public sealed record GetMeeting(int MeetingId);

internal sealed class ListMeetingsValidator : AbstractValidator<ListMeetings>
{
    public ListMeetingsValidator() => this.CheckPaging();
}

internal sealed class ListMeetingsHandler(
    IRequestContext context, IStudentScope scope, MeetingAccess access, IMeetingRepository meetings)
    : IQueryHandler<ListMeetings, AdvisingPage<MeetingView>>
{
    public async Task<Result<AdvisingPage<MeetingView>>> HandleAsync(
        ListMeetings request, CancellationToken cancellationToken)
    {
        int? studentId = null;
        if (access.IsStudent || request.StudentId is not null)
        {
            var student = await scope.ResolveAsync(request.StudentId ?? "me", cancellationToken);
            if (!student.IsSuccess)
            {
                return student.Error!;
            }

            studentId = student.Value;
        }

        var filter = new MeetingFilter(studentId, access.IsStudent ? null : context.RequiredUserId(), request.Status);
        return await meetings.ListAsync(filter, request.Page, request.PageSize, cancellationToken);
    }
}

internal sealed class GetMeetingHandler(MeetingAccess access, IMeetingRepository meetings)
    : IQueryHandler<GetMeeting, MeetingView>
{
    public async Task<Result<MeetingView>> HandleAsync(GetMeeting request, CancellationToken cancellationToken) =>
        await meetings.FindAsync(request.MeetingId, cancellationToken) is { } found
        && await access.CanSeeAsync(found.Meeting.StudentId, found.AdvisorUserId, cancellationToken)
            ? found.Meeting
            : Error.NotFound();
}
