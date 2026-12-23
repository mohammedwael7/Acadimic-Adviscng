using AcademicAdvising.Application.Advising;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Infrastructure.Persistence;

namespace AcademicAdvising.Infrastructure.Advising;

/// <summary>
/// Writes the in-app notification. Email and preferences belong to the notification service (T10), which takes
/// over the inside of this class. The text names no time, because only the client knows the reader's time zone.
/// </summary>
internal sealed class MeetingNotifier(AppDbContext context, TimeProvider clock) : IMeetingNotifier
{
    public void Notify(int userId, MeetingEvent meetingEvent, AdvisingMeeting meeting)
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
        context.Notifications.Add(Notification.InApp(userId,
            new(type, NotificationCategory.Meeting, title, body, RiskId: meeting.RiskId,
                RelatedEntity: nameof(AdvisingMeeting), RelatedEntityId: meeting.MeetingId),
            clock.GetUtcNow().UtcDateTime));
    }
}
