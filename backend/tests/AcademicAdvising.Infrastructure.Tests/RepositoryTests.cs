using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T03.16")]
public sealed class RepositoryTests(SqlServerFixture fixture) : DatabaseTest(fixture)
{
    [Fact]
    public async Task A_user_is_found_by_email_in_any_case_with_their_roles()
    {
        var user = await SaveAsync(NewStudentUser());
        Db.ChangeTracker.Clear();

        var found = await Get<IUserRepository>().GetByEmailAsync($" {user.Email.ToUpperInvariant()} ", Token);

        Assert.True(found!.HasRole(RoleName.Student));
    }

    [Fact]
    public async Task A_student_is_found_by_national_id_with_the_account()
    {
        var student = await StudentAsync(await SemesterAsync());
        Db.ChangeTracker.Clear();

        var found = await Get<IStudentRepository>().GetByNationalIdAsync(student.NationalId, Token);

        Assert.Equal(student.StudentId, found!.StudentId);
        Assert.True(found.User.HasRole(RoleName.Student));
    }

    [Fact]
    public async Task The_draft_is_loaded_with_its_items_and_a_removed_item_is_deleted()
    {
        var (request, courseId) = await DraftWithItemAsync();
        Db.ChangeTracker.Clear();
        var repository = Get<IRegistrationRequestRepository>();

        var draft = await repository.GetDraftAsync(request.StudentId, request.SemesterId, Token);
        Assert.Single(draft!.Items);
        Assert.Equal(2, draft.ValidationResults.Count);

        draft.RemoveCourse(courseId);
        await Get<IUnitOfWork>().SaveChangesAsync(Token);

        Assert.False(await Db.RegistrationRequestItems.AnyAsync(i => i.RequestId == request.RequestId, Token));
        Assert.False(await Db.RegistrationValidationResults.AnyAsync(v => v.RequestId == request.RequestId, Token));
    }

    [Fact]
    public async Task Deleting_a_draft_deletes_its_items_and_results()
    {
        var (request, _) = await DraftWithItemAsync();
        Get<IRegistrationRequestRepository>().DeleteDraft(request);

        await Get<IUnitOfWork>().SaveChangesAsync(Token);

        Assert.False(await Db.RegistrationRequestItems.AnyAsync(i => i.RequestId == request.RequestId, Token));
    }

    [Fact]
    public async Task A_confirmed_request_is_not_returned_as_a_draft_and_cannot_be_deleted()
    {
        var (request, _) = await DraftWithItemAsync();
        request.Confirm(15, null, Now);
        await Db.SaveChangesAsync(Token);
        var repository = Get<IRegistrationRequestRepository>();

        Assert.Null(await repository.GetDraftAsync(request.StudentId, request.SemesterId, Token));
        Assert.Throws<InvalidOperationException>(() => repository.DeleteDraft(request));
    }

    [Fact]
    public async Task Only_courses_with_a_passing_grade_count_as_passed()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var (passed, failed, current) = (await EnrollAsync(), await EnrollAsync(), await EnrollAsync());
        passed.Complete(await GradeAsync("د"), 1.2m, 62, 40, null, Now);
        failed.Complete(await GradeAsync("ر"), 0, 40, 20, null, Now);
        await Db.SaveChangesAsync(Token);

        var ids = await Get<IEnrollmentRepository>().GetPassedCourseIdsAsync(student.StudentId, Token);

        Assert.Equal([passed.CourseId], ids);
        Assert.NotEqual(passed.CourseId, current.CourseId);

        async Task<Enrollment> EnrollAsync() => await SaveAsync(
            Enrollment.Register(student.StudentId, await OfferingAsync(semester), 3, 1, student.UserId));
        Task<GradeScale> GradeAsync(string letter) => Db.GradeScales.SingleAsync(g => g.GradeLetter == letter, Token);
    }

    [Fact]
    public async Task A_dropped_enrollment_frees_its_seat()
    {
        var semester = await SemesterAsync();
        var offering = await OfferingAsync(semester, capacity: 2);
        var (stays, leaves) = (await StudentAsync(semester), await StudentAsync(semester));
        await SaveAsync(Enrollment.Register(stays.StudentId, offering, 3, 1, stays.UserId));
        var dropped = await SaveAsync(Enrollment.Register(leaves.StudentId, offering, 3, 1, leaves.UserId));
        var repository = Get<IEnrollmentRepository>();
        Assert.Equal(2, await repository.CountSeatsTakenAsync(offering.OfferingId, Token));

        dropped.Drop();
        await Db.SaveChangesAsync(Token);

        Assert.Equal(1, await repository.CountSeatsTakenAsync(offering.OfferingId, Token));
    }

    [Fact]
    public async Task Active_rules_include_the_programs_own_but_not_another_programs()
    {
        var own = await SaveAsync(NewCapacity(programId: 2, "40"));
        var other = await SaveAsync(NewCapacity(programId: 3, "50"));
        var inactive = NewCapacity(programId: 2, "30");
        inactive.Deactivate();
        await SaveAsync(inactive);

        var semester = await SemesterAsync();

        var values = (await Get<IAcademicRuleRepository>().GetActiveAsync(2, semester.SemesterId, Token))
            .Where(r => r.RuleCode == AcademicRuleCodes.StreamingCapacity).Select(r => r.AsInt());

        Assert.Equal([60, 40], values);
        Assert.NotEqual(own.RuleId, other.RuleId);

        static AcademicRule NewCapacity(int programId, string value) =>
            new(AcademicRuleCodes.StreamingCapacity, RuleValueType.Int, value, isOfficial: false, "OWNER", programId);
    }

    private async Task<(RegistrationRequest Request, int CourseId)> DraftWithItemAsync()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var period = await PeriodAsync(semester);
        var course = await CourseAsync();
        var request = RegistrationRequest.StartSelf(
            student.StudentId, semester.SemesterId, period.PeriodId, student.UserId);
        var item = request.AddCourse(course.CourseId);
        request.RecordValidation(
        [
            new("CREDIT_MIN", ValidationSeverity.Pass, "الساعات مناسبة", Now),
            new("PREREQ", ValidationSeverity.Pass, "المتطلبات مجتازة", Now, item),
        ]);
        await SaveAsync(request);
        return (request, course.CourseId);
    }
}
