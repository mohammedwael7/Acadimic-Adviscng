using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using FluentValidation;

namespace AcademicAdvising.Application.Registration;

public sealed record GetRegistrationRequest(int RequestId);

/// <summary>Replaces the courses of a draft.</summary>
public sealed record SetRequestCourses(int RequestId, IReadOnlyList<int> CourseIds, byte[] RowVersion);

/// <summary>Checks a draft and keeps the results. A broken rule is an answer here, not an error.</summary>
public sealed record ValidateRegistration(int RequestId);

public sealed record CancelRegistration(int RequestId);

internal sealed class SetRequestCoursesValidator : AbstractValidator<SetRequestCourses>
{
    /// <summary>Far above any load. It only keeps a huge list away from the database.</summary>
    private const int MaxCourses = 50;

    public SetRequestCoursesValidator()
    {
        RuleFor(r => r.CourseIds).Cascade(CascadeMode.Stop).NotNull()
            .Must(ids => ids.Count <= MaxCourses).WithMessage($"الحد الأقصى {MaxCourses} مقررًا في الطلب")
            .Must(ids => ids.Distinct().Count() == ids.Count).WithMessage("المقرر مكرر في الطلب")
            .WithName("المقررات");
        RuleFor(r => r.RowVersion).NotEmpty().WithName("نسخة الطلب");
    }
}

internal sealed class GetRegistrationRequestHandler(RequestEditor editor)
    : IQueryHandler<GetRegistrationRequest, RequestView>
{
    public Task<Result<RequestView>> HandleAsync(
        GetRegistrationRequest request, CancellationToken cancellationToken) =>
        editor.OpenAsync(request.RequestId, cancellationToken);
}

internal sealed class SetRequestCoursesHandler(RequestEditor editor, IRegistrationReader reader)
    : ICommandHandler<SetRequestCourses, RequestView>
{
    public Task<Result<RequestView>> HandleAsync(SetRequestCourses command, CancellationToken cancellationToken) =>
        editor.ChangeAsync(command.RequestId, command.RowVersion, async (request, _, token) =>
        {
            var known = await reader.GetCoursesAsync(
                request.StudentId, request.Semester, command.CourseIds, token);
            if (command.CourseIds.FirstOrDefault(id => !known.ContainsKey(id), -1) is not -1 and var unknown)
            {
                return Error.Validation([new("courseIds", $"المقرر رقم {unknown} غير موجود")]);
            }

            // Only the difference changes, so a course keeps the recommendation it came from.
            var current = request.Items.Select(i => i.CourseId).ToList();
            foreach (var courseId in current.Except(command.CourseIds))
            {
                request.RemoveCourse(courseId);
            }

            foreach (var courseId in command.CourseIds.Except(current))
            {
                request.AddCourse(courseId);
            }

            return null;
        }, cancellationToken);
}

internal sealed class ValidateRegistrationHandler(RequestEditor editor)
    : ICommandHandler<ValidateRegistration, RequestView>
{
    public Task<Result<RequestView>> HandleAsync(
        ValidateRegistration command, CancellationToken cancellationToken) =>
        editor.ChangeAsync(command.RequestId, null, async (request, student, token) =>
        {
            await editor.ValidateAsync(request, student, token);
            return null;
        }, cancellationToken);
}

internal sealed class CancelRegistrationHandler(RequestEditor editor)
    : ICommandHandler<CancelRegistration, RequestView>
{
    public Task<Result<RequestView>> HandleAsync(CancelRegistration command, CancellationToken cancellationToken) =>
        editor.ChangeAsync(command.RequestId, null, (request, _, _) =>
        {
            request.Cancel();
            return Task.FromResult<Error?>(null);
        }, cancellationToken);
}
