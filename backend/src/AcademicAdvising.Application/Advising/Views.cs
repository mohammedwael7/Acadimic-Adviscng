using AcademicAdvising.Domain.Advising;
using FluentValidation;

namespace AcademicAdvising.Application.Advising;

/// <summary>What both sides see of a meeting. The student code is left out, because it is also a password.</summary>
public sealed record MeetingView(
    int MeetingId, MeetingStatus Status, string Topic, int StudentId, string StudentName, int AdvisorId,
    string AdvisorName, bool RequestedByStudent, long? RiskId, DateTime? ScheduledAt, string? Location,
    MeetingMode? MeetingMode, string? CancelReason, DateTime? CompletedAt, DateTime CreatedAt);

public sealed record NoteView(
    int NoteId, int StudentId, int AdvisorId, string AdvisorName, int? MeetingId, string NoteText,
    bool IsVisibleToStudent, DateTime CreatedAt);

public sealed record AdvisingPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public interface IPagedRequest
{
    int Page { get; }

    int PageSize { get; }
}

internal static class PagingRules
{
    public const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;
    private const int MaxPage = 100_000;

    public static void CheckPaging<T>(this AbstractValidator<T> validator) where T : IPagedRequest
    {
        validator.RuleFor(r => r.Page).InclusiveBetween(1, MaxPage).WithName("رقم الصفحة");
        validator.RuleFor(r => r.PageSize).InclusiveBetween(1, MaxPageSize).WithName("حجم الصفحة");
    }
}
