using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Application.Registration;

/// <summary>
/// The only way to open or change an existing request. Every change passes the same checks: the scope, the
/// owner of the draft, its version and the state of the student.
/// </summary>
internal sealed class RequestEditor(
    IRequestContext context, IStudentScope scope, IStudentRepository students, IRegistrationReader reader,
    IRegistrationStore store, RegistrationContext registration, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<Result<RequestView>> OpenAsync(int requestId, CancellationToken cancellationToken)
    {
        var studentId = await ResolveAsync(requestId, cancellationToken);
        if (!studentId.IsSuccess)
        {
            return studentId.Error!;
        }

        var student = (await students.GetByIdAsync(studentId.Value, cancellationToken))!;
        return await ViewAsync((await store.GetAsync(requestId, cancellationToken))!, student, cancellationToken);
    }

    /// <param name="requestId">The request.</param>
    /// <param name="rowVersion">The version the client saw. Null skips the comparison.</param>
    /// <param name="change">Changes the request. An error means that nothing is saved.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    public async Task<Result<RequestView>> ChangeAsync(
        int requestId, byte[]? rowVersion, Func<RegistrationRequest, Student, CancellationToken, Task<Error?>> change,
        CancellationToken cancellationToken)
    {
        var studentId = await ResolveAsync(requestId, cancellationToken);
        if (!studentId.IsSuccess)
        {
            return studentId.Error!;
        }

        Result<RequestView> result = Error.NotFound();
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // Read only after the lock, so that two changes of one student never work on the same old state.
            await store.LockStudentAsync(studentId.Value, token);
            var student = (await students.GetByIdAsync(studentId.Value, token))!;
            var request = (await store.GetAsync(requestId, token))!;
            if ((Refusal(request, student, rowVersion) ?? await change(request, student, token)) is { } error)
            {
                result = error;
                return;
            }

            store.MarkChanged(request);
            await unitOfWork.SaveChangesAsync(token);
            result = await ViewAsync(request, student, token);
        }, cancellationToken);
        return result;
    }

    /// <summary>Checks the draft as it is now and keeps the results with it.</summary>
    public async Task<(RegistrationCheck Check, RegistrationFacts Facts)> ValidateAsync(
        RegistrationRequest request, Student student, CancellationToken cancellationToken)
    {
        var (check, facts) = await CheckAsync(request, student, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        request.RecordValidation(check.Findings.Select(f => new RegistrationValidationResult(
            f.RuleCode, f.Severity, f.Message, now, request.Items.FirstOrDefault(i => i.CourseId == f.CourseId))));
        return (check, facts);
    }

    /// <summary>A draft shows what the rules say now. A closed request shows what they said then.</summary>
    public async Task<RequestView> ViewAsync(
        RegistrationRequest request, Student student, CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<int, CourseFacts> courses;
        ValidationView validation;
        if (request.Status == RequestStatus.Draft)
        {
            var (check, facts) = await CheckAsync(request, student, cancellationToken);
            validation = ValidationView.From(check, facts);
            courses = facts.Courses;
        }
        else
        {
            courses = await reader.GetCoursesAsync(
                student.StudentId, request.Semester, [.. request.Items.Select(i => i.CourseId)], cancellationToken);
            validation = new(false, request.TotalCreditsAtSubmission, null, null,
            [
                .. request.ValidationResults.OrderBy(r => r.ValidationId).Select(r => new RuleResultView(
                    r.RuleCode, r.Severity, r.Item is null ? null : courses[r.Item.CourseId].Code, r.Message)),
            ]);
        }

        var items = request.Items.Select(i => (Item: i, Course: courses[i.CourseId]))
            .OrderBy(i => i.Course.Code, StringComparer.Ordinal).ThenBy(i => i.Course.CourseId)
            .Select(i => new RequestItemView(
                i.Course.CourseId, i.Course.Code, i.Course.Title, i.Course.CreditHours,
                i.Item.SourceRecItemId is not null))
            .ToList();
        return new(request.RequestId, request.StudentId, request.SemesterId, request.PeriodId,
            request.Period.PeriodType, request.Status, request.Mode, request.ConfirmedAt, items, validation,
            store.VersionOf(request));
    }

    /// <summary>A student whose file is not active keeps reading, but registers nothing.</summary>
    public static Error? RefusalOf(Student student) => student.Status == StudentStatus.Active
        ? null
        : Error.Forbidden("حالة القيد لا تسمح بالتسجيل", "STUDENT_NOT_ACTIVE");

    private async Task<Result<int>> ResolveAsync(int requestId, CancellationToken cancellationToken) =>
        await store.GetStudentIdAsync(requestId, cancellationToken) is { } studentId
            ? await scope.ResolveAsync($"{studentId}", cancellationToken)
            : Error.NotFound();

    private Error? Refusal(RegistrationRequest request, Student student, byte[]? rowVersion)
    {
        if (request.Status != RequestStatus.Draft)
        {
            return Error.Conflict("تم إغلاق هذا الطلب ولا يمكن تعديله", "REQUEST_CLOSED");
        }

        if (request.ActingUserId != context.RequiredUserId())
        {
            return Error.Conflict("شخص آخر يعمل على هذا الطلب الآن. ابدأ التسجيل من جديد لتكمله أنت",
                "DRAFT_HELD_BY_OTHER");
        }

        return rowVersion is not null && !rowVersion.AsSpan().SequenceEqual(store.VersionOf(request))
            ? Error.Conflict()
            : RefusalOf(student);
    }

    private async Task<(RegistrationCheck Check, RegistrationFacts Facts)> CheckAsync(
        RegistrationRequest request, Student student, CancellationToken cancellationToken)
    {
        var courseIds = request.Items.Select(i => i.CourseId).ToList();
        var facts = await registration.ReadAsync(
            student, request.Semester, request.Period, courseIds, cancellationToken);
        return (RegistrationRules.Check(facts, courseIds), facts);
    }
}
