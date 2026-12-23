using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Identity;

namespace AcademicAdvising.Application.Advising;

/// <summary>
/// Finds a meeting for the signed-in user. A student reaches their own meetings. An advisor reaches the
/// meetings addressed to them, as long as the student is still theirs. Anything else is "not found".
/// </summary>
internal sealed class MeetingAccess(
    IRequestContext context, IStudentScope scope, IMeetingRepository meetings, IUnitOfWork unitOfWork)
{
    public bool IsStudent => context.Roles.Contains(RoleName.Student);

    public async Task<Result<MeetingView>> ChangeAsync(
        int meetingId, bool advisorOnly, Func<AdvisingMeeting, CancellationToken, Task<Error?>> change, CancellationToken cancellationToken)
    {
        Error? error = null;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var meeting = await meetings.GetForUpdateAsync(meetingId, token);
            error = meeting is not null && !(advisorOnly && IsStudent)
                && await CanSeeAsync(meeting.StudentId, meeting.Advisor.UserId, token)
                    ? await change(meeting, token)
                    : Error.NotFound();
            if (error is null)
            {
                await unitOfWork.SaveChangesAsync(token);
            }
        }, cancellationToken);
        return error is null ? (await meetings.FindAsync(meetingId, cancellationToken))!.Meeting : error;
    }

    public async Task<bool> CanSeeAsync(int studentId, int advisorUserId, CancellationToken cancellationToken) =>
        (IsStudent || advisorUserId == context.RequiredUserId())
        && (await scope.ResolveAsync(studentId.ToString(), cancellationToken)).IsSuccess;
}

internal static class MeetingErrors
{
    public static readonly Error Closed =
        Error.Conflict("اللقاء منتهٍ أو ملغى، ولا يمكن تعديله", "MEETING_CLOSED");

    public static readonly Error NotScheduled =
        Error.Conflict("لا يوجد موعد محدد لهذا اللقاء", "MEETING_NOT_SCHEDULED");
}
