using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>Each test breaks one database rule and names the constraint that must stop it.</summary>
[Trait("Task", "T03.14")]
public sealed class ConstraintTests(SqlServerFixture fixture) : DatabaseTest(fixture)
{
    [Fact]
    public async Task A_student_has_one_draft_per_semester()
    {
        var (student, semester, period) = await StudentWithPeriodAsync();
        await SaveAsync(Draft(student, semester, period));

        await AssertRejectedAsync("UQ_RegistrationRequests_StudentId_SemesterId", Draft(student, semester, period));
    }

    [Fact]
    public async Task A_cancelled_request_does_not_block_a_new_draft()
    {
        var (student, semester, period) = await StudentWithPeriodAsync();
        var first = await SaveAsync(Draft(student, semester, period));
        first.Cancel();

        await SaveAsync(Draft(student, semester, period));

        Assert.Equal(2, await Db.RegistrationRequests.CountAsync(r => r.StudentId == student.StudentId, Token));
    }

    [Fact]
    public async Task A_course_is_enrolled_once_per_semester()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var offering = await OfferingAsync(semester);
        await SaveAsync(Enrollment.Register(student.StudentId, offering, 3, 1, student.UserId));

        await AssertRejectedAsync("UQ_Enrollments_StudentId_CourseId_SemesterId",
            Enrollment.Register(student.StudentId, offering, 3, 2, student.UserId));
    }

    [Fact]
    public async Task An_enrollment_cannot_use_another_courses_offering()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var offering = await OfferingAsync(semester);
        var otherCourse = await CourseAsync();

        await AssertSqlRejectedAsync("FK_Enrollments_CourseOfferings", $"""
            INSERT INTO Enrollments (StudentId, CourseId, SemesterId, OfferingId, CreditHoursAtEnrollment, RegisteredByUserId, AttemptNo)
            VALUES ({student.StudentId}, {otherCourse.CourseId}, {semester.SemesterId}, {offering.OfferingId}, 3, {student.UserId}, 1)
            """);
    }

    [Theory]
    [InlineData("Completed", null)]
    [InlineData("Deprived", null)]
    [InlineData("Registered", "أ")]
    [InlineData("Dropped", "ر")]
    public async Task A_grade_exists_only_with_a_result(string status, string? grade)
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var offering = await OfferingAsync(semester);

        await AssertSqlRejectedAsync("CK_Enrollments_Grade", $"""
            INSERT INTO Enrollments (StudentId, CourseId, SemesterId, OfferingId, Status, GradeLetter, CreditHoursAtEnrollment, RegisteredByUserId, AttemptNo)
            VALUES ({student.StudentId}, {offering.CourseId}, {semester.SemesterId}, {offering.OfferingId}, {status}, {grade}, 3, {student.UserId}, 1)
            """);
    }

    [Fact]
    public async Task Only_an_exempted_course_has_no_offering()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var course = await CourseAsync();
        await SaveAsync(Enrollment.Exempt(student.StudentId, course.CourseId, semester.SemesterId, 3, student.UserId));

        await AssertSqlRejectedAsync("CK_Enrollments_Offering",
            $"UPDATE Enrollments SET RegistrationMode = 'Self' WHERE StudentId = {student.StudentId}");
    }

    [Fact]
    public async Task Withdrawn_is_not_a_status()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        await SaveAsync(Enrollment.Register(student.StudentId, await OfferingAsync(semester), 3, 1, student.UserId));

        // Both CK_Enrollments_Status and CK_Enrollments_Grade refuse it. SQL Server reports either one.
        await AssertSqlRejectedAsync("CK_Enrollments_",
            $"UPDATE Enrollments SET Status = 'Withdrawn', GradeLetter = N'ر' WHERE StudentId = {student.StudentId}");
    }

    [Fact]
    public async Task A_course_cannot_be_its_own_prerequisite()
    {
        var semester = await SemesterAsync();
        var course = await CourseAsync();

        await AssertSqlRejectedAsync("CK_CoursePrerequisites_NotSelf", $"""
            INSERT INTO CoursePrerequisites (CourseId, PrerequisiteCourseId, EffectiveFromSemesterId)
            VALUES ({course.CourseId}, {course.CourseId}, {semester.SemesterId})
            """);
    }

    [Fact]
    public async Task A_prerequisite_is_not_repeated()
    {
        var semester = await SemesterAsync();
        var (course, required) = (await CourseAsync(), await CourseAsync());
        await SaveAsync(new CoursePrerequisite(course.CourseId, required.CourseId, semester.SemesterId));

        await AssertRejectedAsync("UQ_CoursePrerequisites_CourseId_PrerequisiteCourseId_EffectiveFromSemesterId",
            new CoursePrerequisite(course.CourseId, required.CourseId, semester.SemesterId));
    }

    [Fact]
    public async Task A_course_code_is_unique()
    {
        var course = await CourseAsync();

        await AssertRejectedAsync("UQ_Courses_CourseCode_CodeVariant",
            new Course(course.CourseCode, "آخر", 3, CourseScope.Department, 1, departmentId: 1));
    }

    [Fact]
    [Trait("Task", "T04.7")]
    public async Task A_code_can_name_a_second_course_once()
    {
        var course = await CourseAsync();
        await SaveAsync(Second());

        await AssertRejectedAsync("UQ_Courses_CourseCode_CodeVariant", Second());

        Course Second() => new(course.CourseCode, "آخر", 3, CourseScope.Department, 1, 1, codeVariant: "ب");
    }

    [Fact]
    [Trait("Task", "T04.7")]
    public async Task A_plan_prerequisite_belongs_to_a_course_of_the_plan_and_is_another_course()
    {
        var semester = await SemesterAsync();
        var (course, other) = (await CourseAsync(), await CourseAsync());
        var plan = StudyPlan.ForProgram(1, "خطة", 1, semester.SemesterId, 108);
        plan.AddRequiredCourse(course.CourseId, 1, 3, 2, 1);
        await SaveAsync(plan);

        await AssertSqlRejectedAsync("CK_StudyPlanCoursePrerequisites_NotSelf", $"""
            INSERT StudyPlanCoursePrerequisites VALUES ({plan.StudyPlanId}, {course.CourseId}, 1, {course.CourseId})
            """);
        await AssertSqlRejectedAsync("FK_StudyPlanCoursePrerequisites_StudyPlanCourses", $"""
            INSERT StudyPlanCoursePrerequisites VALUES ({plan.StudyPlanId}, {other.CourseId}, 1, {course.CourseId})
            """);
    }

    [Fact]
    public async Task A_course_is_offered_once_per_semester()
    {
        var semester = await SemesterAsync();
        var offering = await OfferingAsync(semester);

        await AssertRejectedAsync("UQ_CourseOfferings_CourseId_SemesterId",
            new CourseOffering(offering.CourseId, semester.SemesterId));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(1, 1)]
    public async Task A_study_plan_has_exactly_one_owner(int? programId, int? divisionId)
    {
        var semester = await SemesterAsync();

        await AssertSqlRejectedAsync("CK_StudyPlans_OneOwner", $"""
            INSERT INTO StudyPlans (ProgramId, DivisionId, PlanName, EffectiveFromSemesterId)
            VALUES ({programId}, {divisionId}, N'خطة', {semester.SemesterId})
            """);
    }

    [Fact]
    public async Task A_program_plan_version_is_unique()
    {
        var semester = await SemesterAsync();
        await SaveAsync(StudyPlan.ForProgram(2, "خطة", 1, semester.SemesterId, 146));

        await AssertRejectedAsync("UQ_StudyPlans_ProgramId_VersionNo",
            StudyPlan.ForProgram(2, "خطة", 1, semester.SemesterId, 146));
    }

    [Fact]
    public async Task A_division_plan_version_is_unique_and_separate_from_program_plans()
    {
        var semester = await SemesterAsync();
        await SaveAsync(StudyPlan.ForDivision(1, "خطة", 1, semester.SemesterId, 146));
        await SaveAsync(StudyPlan.ForDivision(2, "خطة", 1, semester.SemesterId, 146));

        await AssertRejectedAsync("UQ_StudyPlans_DivisionId_VersionNo",
            StudyPlan.ForDivision(1, "خطة", 1, semester.SemesterId, 146));
    }

    [Fact]
    public async Task A_national_id_is_unique()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);

        await AssertRejectedAsync("UQ_Students_NationalId",
            new Student(NewStudentUser(), student.NationalId, "OTHER-1", 1, semester.SemesterId));
    }

    [Fact]
    public async Task A_student_number_is_unique()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);

        await AssertRejectedAsync("UQ_Students_StudentNumber",
            new Student(NewStudentUser(), "39912310000001", student.StudentNumber, 1, semester.SemesterId));
    }

    [Fact]
    public async Task An_email_is_unique()
    {
        var user = await SaveAsync(NewStudentUser());

        await AssertSqlRejectedAsync("UQ_Users_Email",
            $"INSERT INTO Users (Email, PasswordHash, FullNameAr) VALUES ({user.Email.ToUpperInvariant()}, 'x', N'س')");
    }

    [Theory]
    [InlineData("CK_Users_Email", "UPDATE Users SET Email = 'not-an-email'")]
    [InlineData("CK_Students_AcademicLevel", "UPDATE Students SET AcademicLevel = 5")]
    [InlineData("CK_Students_NationalId", "UPDATE Students SET NationalId = '123'")]
    [InlineData("CK_Students_Status", "UPDATE Students SET Status = 'Withdrawn'")]
    [InlineData("CK_Students_Gender", "UPDATE Students SET Gender = 'X'")]
    public async Task Invalid_student_values_are_rejected(string constraint, string sql)
    {
        await StudentAsync(await SemesterAsync());

        await AssertSqlRejectedAsync(constraint, System.Runtime.CompilerServices.FormattableStringFactory.Create(sql));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task A_streaming_preference_is_from_1_to_10(int order)
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);

        await AssertSqlRejectedAsync("CK_StudentProgramChoices_PreferenceOrder", $"""
            INSERT INTO StudentProgramChoices (StudentId, ProgramId, PreferenceOrder, RoundSemesterId)
            VALUES ({student.StudentId}, 1, {order}, {semester.SemesterId})
            """);
    }

    [Theory]
    [InlineData(1, 2, "UQ_StudentProgramChoices_StudentId_PreferenceOrder_RoundSemesterId")]
    [InlineData(2, 1, "UQ_StudentProgramChoices_StudentId_ProgramId_RoundSemesterId")]
    public async Task Preferences_do_not_repeat(byte order, int programId, string constraint)
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        await SaveAsync(new StudentProgramChoice(student.StudentId, 1, 1, semester.SemesterId));

        await AssertRejectedAsync(constraint,
            new StudentProgramChoice(student.StudentId, programId, order, semester.SemesterId));
    }

    [Fact]
    public async Task A_student_has_one_current_advisor_and_a_history()
    {
        var student = await StudentAsync(await SemesterAsync());
        var advisor = await AdvisorAsync();
        var first = await SaveAsync(Assignment());
        first.End(Today);
        await SaveAsync(Assignment());

        await AssertRejectedAsync("UQ_AdvisorAssignments_StudentId", Assignment());

        AdvisorAssignment Assignment() => new(student.StudentId, advisor.AdvisorId, Today, advisor.UserId);
    }

    [Fact]
    public async Task A_student_has_one_current_study_plan()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var plan = await SaveAsync(StudyPlan.ForDivision(1, "خطة", 1, semester.SemesterId, 146));
        await SaveAsync(new StudentStudyPlan(student.StudentId, plan.StudyPlanId, Today));

        await AssertRejectedAsync("UQ_StudentStudyPlans_StudentId",
            new StudentStudyPlan(student.StudentId, plan.StudyPlanId, Today));
    }

    [Fact]
    public async Task An_open_risk_is_unique_until_it_is_resolved()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var run = await SaveAsync(new RiskDetectionRun(RunTrigger.Manual, semester.SemesterId, Now));
        var first = await SaveAsync(NewRisk());
        first.Resolve(run, Now);
        await SaveAsync(NewRisk());

        await AssertRejectedAsync("UQ_AcademicRisks_StudentId_RiskType_ScopeKey", NewRisk());

        AcademicRisk NewRisk() => new(student.StudentId, semester.SemesterId, RiskType.LowCgpa,
            new RiskFinding(RiskSeverity.High, "المعدل أقل من 1.0"), run, Now);
    }

    [Fact]
    public async Task A_resolved_risk_has_a_time()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var run = await SaveAsync(new RiskDetectionRun(RunTrigger.Manual, semester.SemesterId, Now));
        await SaveAsync(new AcademicRisk(student.StudentId, semester.SemesterId, RiskType.BehindPlan,
            new RiskFinding(RiskSeverity.Low, "سبب"), run, Now));

        await AssertSqlRejectedAsync("CK_AcademicRisks_ResolvedAt", $"UPDATE AcademicRisks SET Status = 'Resolved'");
    }

    [Fact]
    public async Task An_improvement_plan_needs_a_risk_or_a_warning()
    {
        var student = await StudentAsync(await SemesterAsync());
        var advisor = await AdvisorAsync();

        await AssertSqlRejectedAsync("CK_ImprovementPlans_Cause", $"""
            INSERT INTO ImprovementPlans (StudentId, AdvisorId, Goals, StartDate)
            VALUES ({student.StudentId}, {advisor.AdvisorId}, N'هدف', {Today})
            """);
    }

    [Theory]
    [InlineData("CK_RegistrationRequests_ConfirmedAt", "UPDATE RegistrationRequests SET Status = 'Confirmed'")]
    [InlineData("CK_RegistrationRequests_AssistReason", "UPDATE RegistrationRequests SET Mode = 'Assisted'")]
    [InlineData("CK_RegistrationRequests_Status", "UPDATE RegistrationRequests SET Status = 'Approved'")]
    public async Task Invalid_request_values_are_rejected(string constraint, string sql)
    {
        var (student, semester, period) = await StudentWithPeriodAsync();
        await SaveAsync(Draft(student, semester, period));

        await AssertSqlRejectedAsync(constraint, System.Runtime.CompilerServices.FormattableStringFactory.Create(sql));
    }

    [Fact]
    public async Task A_registration_period_closes_after_it_opens()
    {
        await PeriodAsync(await SemesterAsync());

        await AssertSqlRejectedAsync("CK_RegistrationPeriods_Window",
            $"UPDATE RegistrationPeriods SET ScheduledCloseAt = ScheduledOpenAt");
    }

    [Fact]
    public async Task Publishing_for_all_programs_is_unique_too()
    {
        var semester = await SemesterAsync();
        await SaveAsync(new GradePublication(semester.SemesterId, ResultType.Final));

        await AssertRejectedAsync("UQ_GradePublications_SemesterId_ProgramId_ResultType",
            new GradePublication(semester.SemesterId, ResultType.Final));
    }

    [Fact]
    public async Task One_event_gives_one_notification_per_channel()
    {
        var user = await SaveAsync(NewStudentUser());
        var content = new NotificationContent("RISK_NEW", NotificationCategory.Risk, "عنوان", "نص", DedupKey: "risk-1");
        await SaveAsync(Notification.InApp(user.UserId, content, Now));
        await SaveAsync(Notification.ByEmail(user.UserId, user.Email, content));

        await AssertRejectedAsync("UQ_Notifications_UserId_Channel_DedupKey",
            Notification.InApp(user.UserId, content, Now));
    }

    [Fact]
    public async Task A_semester_has_one_summary_per_student()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var figures = new SemesterFigures(2.13m, 2.13m, 11, 8, 11, 8, 1, Domain.AcademicPolicy.StandingCode.Good);
        await SaveAsync(new StudentSemesterSummary(student.StudentId, semester.SemesterId, figures, Now));

        await AssertRejectedAsync("UQ_StudentSemesterSummaries_StudentId_SemesterId",
            new StudentSemesterSummary(student.StudentId, semester.SemesterId, figures, Now));
    }

    [Fact]
    public async Task Deleting_a_course_with_grades_is_refused()
    {
        var semester = await SemesterAsync();
        var student = await StudentAsync(semester);
        var offering = await OfferingAsync(semester);
        await SaveAsync(Enrollment.Register(student.StudentId, offering, 3, 1, student.UserId));

        await AssertSqlRejectedAsync("FK_", $"DELETE FROM Courses WHERE CourseId = {offering.CourseId}");
    }

    private async Task<(Student, Semester, RegistrationPeriod)> StudentWithPeriodAsync()
    {
        var semester = await SemesterAsync();
        return (await StudentAsync(semester), semester, await PeriodAsync(semester));
    }

    private static RegistrationRequest Draft(Student student, Semester semester, RegistrationPeriod period) =>
        RegistrationRequest.StartSelf(student.StudentId, semester.SemesterId, period.PeriodId, student.UserId);
}
