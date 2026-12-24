using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>
/// The gate of phase T03: one student's journey through every module, saved by the real repositories and unit
/// of work. It ends by checking that no Phase 1 table was left unused.
/// </summary>
[Trait("Gate", "T03")]
public sealed class PhaseGateTests(SqlServerFixture fixture) : DatabaseTest(fixture)
{
    [Fact]
    public async Task One_students_journey_reaches_every_table()
    {
        var unitOfWork = Get<IUnitOfWork>();

        // The faculty prepares the semester, the plan and the offerings.
        var semester = await SemesterAsync();
        semester.Start();
        var (course, prerequisite, elective) = (await CourseAsync(), await CourseAsync(), await CourseAsync());
        await SaveAsync(new CoursePrerequisite(course.CourseId, prerequisite.CourseId, semester.SemesterId));
        var plan = StudyPlan.ForProgram(1, "خطة", 1, semester.SemesterId, 146);
        plan.AddRequiredCourse(course.CourseId, 1, 3, 2, 1);
        plan.AddRequiredCourse(prerequisite.CourseId, 1, 3, 1, 1);
        plan.AddPrerequisite(course.CourseId, [prerequisite.CourseId]);
        plan.AddElectiveCourse(elective.CourseId, 1, plan.AddElectiveGroup("اختياري", 3), 3, null, null);
        plan.SetRequirement(1, 30);
        plan.Activate();
        await SaveAsync(plan);
        var offering = await SaveAsync(new CourseOffering(prerequisite.CourseId, semester.SemesterId, capacity: 60));
        var period = await PeriodAsync(semester);
        period.Open(null);

        // The student joins, is streamed, and gets a plan and an advisor.
        var student = NewStudent(semester);
        Get<IStudentRepository>().Add(student);
        await unitOfWork.SaveChangesAsync(Token);
        var advisor = await AdvisorAsync();
        var choice = new StudentProgramChoice(student.StudentId, 1, 1, semester.SemesterId);
        choice.Decide(assigned: true, Now);
        student.AssignProgram(1);
        Db.AddRange(
            choice,
            new StudentStudyPlan(student.StudentId, plan.StudyPlanId, Today),
            new AdvisorAssignment(student.StudentId, advisor.AdvisorId, Today, advisor.UserId),
            new RefreshToken(student.UserId, $"{Guid.NewGuid():N}", Now, Now.AddDays(7)),
            new PasswordResetCode(advisor.UserId, "hash", Now, TimeSpan.FromMinutes(15)));

        // The system recommends a course and the student registers it with an approved exception.
        var recommendations = new CourseRecommendationSet(student.StudentId, semester.SemesterId, Now);
        var recommended = recommendations.AddItem(prerequisite.CourseId, RecommendationKind.Mandatory, 1, "PLAN");
        await SaveAsync(recommendations);
        var exception = await SaveAsync(new RuleOverride(student.StudentId, semester.SemesterId,
            AcademicRuleCodes.MinCreditLoad, "سبب", "قرار 1", advisor.UserId, Now));
        var request = RegistrationRequest.StartSelf(
            student.StudentId, semester.SemesterId, period.PeriodId, student.UserId);
        var item = request.AddCourse(prerequisite.CourseId, recommended.RecItemId);
        request.RecordValidation(
            [new(AcademicRuleCodes.MinCreditLoad, ValidationSeverity.Warning, "أقل من الحد", Now, item)]);
        Get<IRegistrationRequestRepository>().Add(request);
        await unitOfWork.SaveChangesAsync(Token);
        request.Confirm(3, null, Now);
        exception.Use(Now);
        var enrollment = Enrollment.Register(student.StudentId, offering, 3, 1, student.UserId,
            EnrollmentMode.Override, item.ItemId, exception.OverrideId);
        Get<IEnrollmentRepository>().Add(enrollment);
        await unitOfWork.SaveChangesAsync(Token);

        // The course is failed, so the results lead to a risk, a warning and an improvement plan.
        enrollment.Complete(
            await Db.GradeScales.SingleAsync(g => g.GradeLetter == GradeScale.Failed, Token), 0, 40, 20, null, Now);
        var publication = new GradePublication(semester.SemesterId, ResultType.Final);
        publication.Publish(advisor.UserId, Now);
        var run = new RiskDetectionRun(RunTrigger.SemesterClose, semester.SemesterId, Now);
        var risk = new AcademicRisk(student.StudentId, semester.SemesterId, RiskType.LowCgpa,
            new RiskFinding(RiskSeverity.High, "المعدل أقل من 1.0", MetricName: "CGPA", MetricValue: 0), run, Now);
        run.Finish(1, 1, 0, Now);
        Db.AddRange(publication, risk, new StudentSemesterSummary(student.StudentId, semester.SemesterId,
            new SemesterFigures(0, 0, 3, 0, 3, 0, 1, StandingCode.Warning), Now));
        await unitOfWork.SaveChangesAsync(Token);
        var warning = await SaveAsync(new AcademicWarning(
            student.StudentId, semester.SemesterId, 1, WarningReason.LowCgpa, 0, Now, null, risk.RiskId));
        var improvement = new ImprovementPlan(
            student.StudentId, advisor.AdvisorId, "رفع المعدل", Today, warning.WarningId, risk.RiskId);
        improvement.AddCourseChange(ImprovementAction.RepeatCourse, "رسوب", prerequisite.CourseId,
            semester.SemesterId, PlanChange.Added, maxPerChange: 2);
        await SaveAsync(improvement);

        // The advisor meets the student.
        var meeting = new AdvisingMeeting(student.StudentId, advisor.AdvisorId, student.UserId, "المعدل");
        meeting.Schedule(Now.AddDays(1), "مكتب 5", Now);
        meeting.Complete(Now.AddDays(1));
        await SaveAsync(meeting);
        Db.AddRange(
            new AdvisingNote(student.StudentId, advisor.AdvisorId, "ملاحظة", true, meeting.MeetingId),
            Notification.InApp(student.UserId, new NotificationContent(
                "WARNING_ISSUED", NotificationCategory.Warning, "إنذار", "نص", RiskId: risk.RiskId), Now),
            new AuditLog(advisor.UserId, "UseOverride", "RuleOverrides", $"{exception.OverrideId}",
                AuditCategory.Override, Now, student.UserId, "سبب"));
        await unitOfWork.SaveChangesAsync(Token);

        Assert.Empty(await EmptyTablesAsync());
        Assert.Empty(await Get<IEnrollmentRepository>().GetPassedCourseIdsAsync(student.StudentId, Token));
    }

    private async Task<List<string>> EmptyTablesAsync()
    {
        var tables = Db.Model.GetEntityTypes().Select(t => t.GetTableName()!).Distinct().ToList();
        Assert.Equal(46, tables.Count);
        var empty = new List<string>();
        foreach (var table in tables)
        {
#pragma warning disable EF1002 // The table names come from the EF model, not from input.
            var rows = await Db.Database.SqlQueryRaw<int>($"SELECT COUNT(*) AS Value FROM [{table}]").SingleAsync(Token);
#pragma warning restore EF1002
            if (rows == 0)
            {
                empty.Add(table);
            }
        }

        return empty;
    }
}
