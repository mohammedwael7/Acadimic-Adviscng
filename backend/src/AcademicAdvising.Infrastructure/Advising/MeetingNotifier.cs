using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Notifications;

namespace AcademicAdvising.Infrastructure.Advising;

/// <summary>
/// Words the message and hands it to the shared <see cref="INotifier"/>, which also decides about the email.
/// The text names no time, because only the client knows the reader's time zone.
/// </summary>
internal sealed class MeetingNotifier(INotifier notifier) : IMeetingNotifier
{
    public Task NotifyAsync(
        int userId, MeetingEvent meetingEvent, AdvisingMeeting meeting, CancellationToken cancellationToken = default)
    {
        var (type, title, body) = meetingEvent switch
        {
            MeetingEvent.Requested => ("MEETING_REQUESTED", "طلب لقاء جديد",
                $"يوجد طلب لقاء بموضوع: {meeting.Topic}."),
            MeetingEvent.Scheduled => ("MEETING_SCHEDULED", "تم تحديد موعد اللقاء",
                $"حدد المرشد موعد ومكان اللقاء بموضوع: {meeting.Topic}. افتح اللقاء لعرض التفاصيل."),
            MeetingEvent.Rescheduled => ("MEETING_RESCHEDULED", "تغير موعد اللقاء",
                $"عدّل المرشد موعد أو مكان اللقاء بموضوع: {meeting.Topic}. افتح اللقاء لعرض التفاصيل."),
            MeetingEvent.Rejected => ("MEETING_REJECTED", "تم رفض طلب اللقاء",
                $"رفض المرشد طلب اللقاء بموضوع: {meeting.Topic}. السبب: {meeting.CancelReason}"),
            MeetingEvent.Cancelled => ("MEETING_CANCELLED", "تم إلغاء اللقاء",
                $"أُلغي اللقاء بموضوع: {meeting.Topic}. السبب: {meeting.CancelReason}"),
            _ => throw new ArgumentOutOfRangeException(nameof(meetingEvent), meetingEvent, null),
        };
        return notifier.NotifyAsync(userId,
            new(type, NotificationCategory.Meeting, title, body, RiskId: meeting.RiskId,
                RelatedEntity: nameof(AdvisingMeeting), RelatedEntityId: meeting.MeetingId),
            cancellationToken);
    }
}
