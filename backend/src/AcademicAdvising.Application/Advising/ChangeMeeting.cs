using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Registration;
using FluentValidation;

namespace AcademicAdvising.Application.Advising;

/// <summary>Sets the time and place, or moves a meeting that already has them.</summary>
public sealed record ScheduleMeeting(
    int MeetingId, DateTime? ScheduledAt, string? Location, MeetingMode? MeetingMode = null);

/// <summary>A student calls the meeting off, or an advisor refuses it or calls it off.</summary>
public sealed record CancelMeeting(int MeetingId, string? Reason);

public sealed record CompleteMeeting(int MeetingId);

/// <summary>The student did not come.</summary>
public sealed record RecordNoShow(int MeetingId);

internal static class MeetingRules
{
    public static IRuleBuilderOptions<T, DateTime?> IsFutureTime<T>(
        this IRuleBuilderInitial<T, DateTime?> rule, TimeProvider clock) =>
        rule.Cascade(CascadeMode.Stop).NotNull()
            .Must(time => time!.Value.Kind != DateTimeKind.Unspecified)
            .WithMessage("الموعد يجب أن يحدد المنطقة الزمنية، مثل 2026-12-24T10:00:00Z")
            .Must(time => time!.Value.ToUniversalTime() > clock.GetUtcNow().UtcDateTime)
            .WithMessage("الموعد يجب أن يكون في المستقبل").WithName("الموعد");

    public static IRuleBuilderOptions<T, string?> IsLocation<T>(this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty().MaximumLength(200).WithName("المكان أو الرابط");
}

internal sealed class ScheduleMeetingValidator : AbstractValidator<ScheduleMeeting>
{
    public ScheduleMeetingValidator(TimeProvider clock)
    {
        RuleFor(r => r.ScheduledAt).IsFutureTime(clock);
        RuleFor(r => r.Location).IsLocation();
        RuleFor(r => r.MeetingMode).IsInEnum().WithName("نوع اللقاء");
    }
}

internal sealed class CancelMeetingValidator : AbstractValidator<CancelMeeting>
{
    public CancelMeetingValidator() => RuleFor(r => r.Reason).NotEmpty().MaximumLength(300).WithName("السبب");
}

internal sealed class ScheduleMeetingHandler(
    MeetingAccess access, IMeetingRepository meetings, IMeetingNotifier notifier, TimeProvider clock)
    : ICommandHandler<ScheduleMeeting, MeetingView>
{
    public Task<Result<MeetingView>> HandleAsync(ScheduleMeeting request, CancellationToken cancellationToken) =>
        access.ChangeAsync(request.MeetingId, advisorOnly: true,
            (meeting, token) => ScheduleAsync(meeting, request, token), cancellationToken);

    private async Task<Error?> ScheduleAsync(
        AdvisingMeeting meeting, ScheduleMeeting request, CancellationToken cancellationToken)
    {
        if (!meeting.IsOpen)
        {
            return MeetingErrors.Closed;
        }

        var (oldTime, oldLocation, oldMode) = (meeting.ScheduledAt, meeting.Location, meeting.MeetingMode);
        meeting.Schedule(request.ScheduledAt!.Value.ToUniversalTime(), request.Location!,
            clock.GetUtcNow().UtcDateTime, request.MeetingMode);
        if (oldTime is null)
        {
            await notifier.NotifyAsync(meeting.Student.UserId, MeetingEvent.Scheduled, meeting, cancellationToken);
        }
        else if ((oldTime, oldLocation, oldMode) != (meeting.ScheduledAt, meeting.Location, meeting.MeetingMode))
        {
            meetings.AuditMove(meeting, oldTime.Value, oldLocation);
            await notifier.NotifyAsync(
                meeting.Student.UserId, MeetingEvent.Rescheduled, meeting, cancellationToken);
        }

        return null;
    }
}

internal sealed class CancelMeetingHandler(MeetingAccess access, IMeetingNotifier notifier)
    : ICommandHandler<CancelMeeting, MeetingView>
{
    public Task<Result<MeetingView>> HandleAsync(CancelMeeting request, CancellationToken cancellationToken) =>
        access.ChangeAsync(request.MeetingId, advisorOnly: false, async (meeting, token) =>
        {
            if (!meeting.IsOpen)
            {
                return MeetingErrors.Closed;
            }

            var refused = !access.IsStudent && meeting.Status == MeetingStatus.Requested;
            meeting.Cancel(request.Reason!);
            await notifier.NotifyAsync(
                access.IsStudent ? meeting.Advisor.UserId : meeting.Student.UserId,
                refused ? MeetingEvent.Rejected : MeetingEvent.Cancelled, meeting, token);
            return null;
        }, cancellationToken);
}

internal sealed class CompleteMeetingHandler(MeetingAccess access, TimeProvider clock)
    : ICommandHandler<CompleteMeeting, MeetingView>
{
    public Task<Result<MeetingView>> HandleAsync(CompleteMeeting request, CancellationToken cancellationToken) =>
        access.CloseAsync(request.MeetingId, clock, (meeting, now) => meeting.Complete(now), cancellationToken);
}

internal sealed class RecordNoShowHandler(MeetingAccess access, TimeProvider clock)
    : ICommandHandler<RecordNoShow, MeetingView>
{
    public Task<Result<MeetingView>> HandleAsync(RecordNoShow request, CancellationToken cancellationToken) =>
        access.CloseAsync(request.MeetingId, clock, (meeting, now) => meeting.MarkNoShow(now), cancellationToken);
}

internal static class MeetingClosing
{
    /// <summary>Records what happened, once the time of the meeting has come.</summary>
    public static Task<Result<MeetingView>> CloseAsync(
        this MeetingAccess access, int meetingId, TimeProvider clock, Action<AdvisingMeeting, DateTime> close,
        CancellationToken cancellationToken) =>
        access.ChangeAsync(meetingId, advisorOnly: true,
            (meeting, _) => Task.FromResult(Close(meeting, clock.GetUtcNow().UtcDateTime, close)), cancellationToken);

    private static Error? Close(AdvisingMeeting meeting, DateTime now, Action<AdvisingMeeting, DateTime> close)
    {
        if (meeting.Status != MeetingStatus.Scheduled)
        {
            return MeetingErrors.NotScheduled;
        }

        if (meeting.ScheduledAt > now)
        {
            return Error.RuleViolation("لا يمكن إنهاء اللقاء الآن",
                [new("MEETING_NOT_STARTED", ValidationSeverity.Fail, "موعد اللقاء لم يأتِ بعد")]);
        }

        close(meeting, now);
        return null;
    }
}
