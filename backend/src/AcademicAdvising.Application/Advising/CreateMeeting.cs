using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Registration;
using FluentValidation;

namespace AcademicAdvising.Application.Advising;

/// <summary>
/// A student sends the topic only. An advisor names the student, and may set the time and place at once.
/// </summary>
public sealed record CreateMeeting(
    string? Topic, int? StudentId = null, long? RiskId = null, DateTime? ScheduledAt = null, string? Location = null,
    MeetingMode? MeetingMode = null);

internal sealed class CreateMeetingValidator : AbstractValidator<CreateMeeting>
{
    public CreateMeetingValidator(TimeProvider clock)
    {
        RuleFor(r => r.Topic).NotEmpty().MaximumLength(200).WithName("الموضوع");
        When(r => r.ScheduledAt is not null || r.Location is not null || r.MeetingMode is not null, () =>
        {
            RuleFor(r => r.ScheduledAt).IsFutureTime(clock);
            RuleFor(r => r.Location).IsLocation();
            RuleFor(r => r.MeetingMode).IsInEnum().WithName("نوع اللقاء");
        });
    }
}

internal sealed class CreateMeetingHandler(
    IRequestContext context, IStudentScope scope, MeetingAccess access, IMeetingRepository meetings,
    IMeetingNotifier notifier, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<CreateMeeting, MeetingView>
{
    public async Task<Result<MeetingView>> HandleAsync(CreateMeeting request, CancellationToken cancellationToken)
    {
        if (CheckRole(request) is { } refused)
        {
            return refused;
        }

        var student = await scope.ResolveAsync(request.StudentId?.ToString() ?? "me", cancellationToken);
        if (!student.IsSuccess)
        {
            return student.Error!;
        }

        if (await meetings.GetCurrentSidesAsync(student.Value, cancellationToken) is not { } sides)
        {
            return Error.RuleViolation("لا يمكن طلب لقاء الآن",
                [new("NO_CURRENT_ADVISOR", ValidationSeverity.Fail, "لا يوجد مرشد أكاديمي حالي لك")]);
        }

        if (request.RiskId is { } riskId
            && !await meetings.IsRiskOfStudentAsync(riskId, student.Value, cancellationToken))
        {
            return Error.Validation([new("riskId", "الخطر غير موجود لهذا الطالب")]);
        }

        var meeting = new AdvisingMeeting(student.Value, sides.AdvisorId, context.RequiredUserId(), request.Topic!,
            await meetings.GetCurrentSemesterIdAsync(cancellationToken), riskId: request.RiskId);
        if (request.ScheduledAt is { } time)
        {
            meeting.Schedule(
                time.ToUniversalTime(), request.Location!, clock.GetUtcNow().UtcDateTime, request.MeetingMode);
        }

        // The notification points at the meeting, whose id exists only after the first save.
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            meetings.Add(meeting);
            await unitOfWork.SaveChangesAsync(token);
            await notifier.NotifyAsync(
                access.IsStudent ? sides.AdvisorUserId : sides.StudentUserId,
                meeting.Status == MeetingStatus.Scheduled ? MeetingEvent.Scheduled : MeetingEvent.Requested, meeting,
                token);
            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return (await meetings.FindAsync(meeting.MeetingId, cancellationToken))!.Meeting;
    }

    private Error? CheckRole(CreateMeeting request)
    {
        if (!access.IsStudent)
        {
            return request.StudentId is null ? Error.Validation([new("studentId", "حدد الطالب")]) : null;
        }

        if (request.ScheduledAt is not null || request.Location is not null || request.MeetingMode is not null)
        {
            return Error.Validation([new("scheduledAt", "المرشد هو من يحدد الموعد والمكان")]);
        }

        return request.RiskId is null
            ? null
            : Error.Validation([new("riskId", "المرشد هو من يربط اللقاء بخطر")]);
    }
}
