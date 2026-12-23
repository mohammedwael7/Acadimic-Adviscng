using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;
using FluentValidation;

namespace AcademicAdvising.Application.Catalog;

/// <param name="CourseId">The course.</param>
/// <param name="Student">
/// A student id, or "me": the hours and prerequisites are those of this student's plan. A student may leave it out.
/// </param>
public sealed record GetCourse(int CourseId, string? Student);

/// <inheritdoc cref="GetCourse"/>
public sealed record GetCoursePrerequisites(int CourseId, string? Student);

/// <summary>The courses offered in a semester.</summary>
public sealed record GetOfferings(int SemesterId);

internal sealed class GetOfferingsValidator : AbstractValidator<GetOfferings>
{
    public GetOfferingsValidator() => RuleFor(q => q.SemesterId).GreaterThan(0).WithName("الفصل الدراسي");
}

internal sealed class GetCourseHandler(ICatalogRepository catalog, IStudentScope scope, IRequestContext context)
    : IQueryHandler<GetCourse, CourseDetails>
{
    public async Task<Result<CourseDetails>> HandleAsync(GetCourse request, CancellationToken cancellationToken)
    {
        // Students read about their own plan without asking for it. Other users have none.
        var student = request.Student ?? (context.Roles.Contains(RoleName.Student) ? "me" : null);
        int? studentId = null;
        if (student is not null)
        {
            var allowed = await scope.ResolveAsync(student, cancellationToken);
            if (!allowed.IsSuccess)
            {
                return allowed.Error!;
            }

            studentId = allowed.Value;
        }

        return await catalog.GetCourseAsync(request.CourseId, studentId, cancellationToken) is { } course
            ? course
            : Error.NotFound("المقرر غير موجود");
    }
}

internal sealed class GetCoursePrerequisitesHandler(IQueryHandler<GetCourse, CourseDetails> courses)
    : IQueryHandler<GetCoursePrerequisites, CoursePrerequisites>
{
    public async Task<Result<CoursePrerequisites>> HandleAsync(
        GetCoursePrerequisites request, CancellationToken cancellationToken)
    {
        var found = await courses.HandleAsync(new(request.CourseId, request.Student), cancellationToken);
        return found.IsSuccess
            ? new CoursePrerequisites(
                found.Value.StudyPlanId, found.Value.Prerequisites, found.Value.UnknownPrerequisites)
            : found.Error!;
    }
}

internal sealed class GetOfferingsHandler(ICatalogRepository catalog) : IQueryHandler<GetOfferings, OfferingItem[]>
{
    public async Task<Result<OfferingItem[]>> HandleAsync(GetOfferings request, CancellationToken cancellationToken) =>
        (await catalog.GetOfferingsAsync(request.SemesterId, cancellationToken)).ToArray();
}
