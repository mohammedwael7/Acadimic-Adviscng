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
using AcademicAdvising.Domain.Organization;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using AcademicAdvising.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace AcademicAdvising.Infrastructure.Persistence;

/// <summary>The 44 Phase 1 tables plus RefreshTokens and PasswordResetCodes. Table names are the DbSet names.</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Identity
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetCode> PasswordResetCodes => Set<PasswordResetCode>();

    // Organization
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Division> Divisions => Set<Division>();
    public DbSet<AcademicProgram> Programs => Set<AcademicProgram>();
    public DbSet<ProgramDivision> ProgramDivisions => Set<ProgramDivision>();

    // Academic calendar
    public DbSet<Semester> Semesters => Set<Semester>();
    public DbSet<RegistrationPeriod> RegistrationPeriods => Set<RegistrationPeriod>();
    public DbSet<CourseOffering> CourseOfferings => Set<CourseOffering>();
    public DbSet<GradePublication> GradePublications => Set<GradePublication>();

    // Catalog and curriculum
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CoursePrerequisite> CoursePrerequisites => Set<CoursePrerequisite>();
    public DbSet<StudyPlan> StudyPlans => Set<StudyPlan>();
    public DbSet<StudyPlanCourse> StudyPlanCourses => Set<StudyPlanCourse>();
    public DbSet<StudyPlanCoursePrerequisite> StudyPlanCoursePrerequisites => Set<StudyPlanCoursePrerequisite>();
    public DbSet<PlanElectiveGroup> PlanElectiveGroups => Set<PlanElectiveGroup>();
    public DbSet<RequirementCategory> RequirementCategories => Set<RequirementCategory>();
    public DbSet<GraduationRequirement> GraduationRequirements => Set<GraduationRequirement>();

    // People
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentProgramChoice> StudentProgramChoices => Set<StudentProgramChoice>();
    public DbSet<StudentStudyPlan> StudentStudyPlans => Set<StudentStudyPlan>();
    public DbSet<Advisor> Advisors => Set<Advisor>();
    public DbSet<AdvisorAssignment> AdvisorAssignments => Set<AdvisorAssignment>();

    // Academic policy
    public DbSet<GradeScale> GradeScales => Set<GradeScale>();
    public DbSet<AcademicStanding> AcademicStandings => Set<AcademicStanding>();
    public DbSet<AcademicRule> AcademicRules => Set<AcademicRule>();
    public DbSet<RuleOverride> RuleOverrides => Set<RuleOverride>();

    // Registration and academic records
    public DbSet<RegistrationRequest> RegistrationRequests => Set<RegistrationRequest>();
    public DbSet<RegistrationRequestItem> RegistrationRequestItems => Set<RegistrationRequestItem>();
    public DbSet<RegistrationValidationResult> RegistrationValidationResults => Set<RegistrationValidationResult>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<StudentSemesterSummary> StudentSemesterSummaries => Set<StudentSemesterSummary>();

    // Risk and improvement
    public DbSet<RiskDetectionRun> RiskDetectionRuns => Set<RiskDetectionRun>();
    public DbSet<AcademicRisk> AcademicRisks => Set<AcademicRisk>();
    public DbSet<AcademicWarning> AcademicWarnings => Set<AcademicWarning>();
    public DbSet<ImprovementPlan> ImprovementPlans => Set<ImprovementPlan>();
    public DbSet<ImprovementPlanItem> ImprovementPlanItems => Set<ImprovementPlanItem>();

    // Advising and recommendations
    public DbSet<AdvisingMeeting> AdvisingMeetings => Set<AdvisingMeeting>();
    public DbSet<AdvisingNote> AdvisingNotes => Set<AdvisingNote>();
    public DbSet<CourseRecommendationSet> CourseRecommendationSets => Set<CourseRecommendationSet>();
    public DbSet<CourseRecommendationItem> CourseRecommendationItems => Set<CourseRecommendationItem>();

    // Notifications and audit
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

        // EF would cascade every required relationship. Deleting a course must never erase grades, so nothing
        // cascades unless a configuration says so.
        configurationBuilder.Conventions.Remove(typeof(CascadeDeleteConvention));
        configurationBuilder.Conventions.Remove(typeof(SqlServerOnDeleteConvention));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.SeedReferenceData();

        // The documented naming: UQ_ for unique indexes, IX_ (the EF default) for the others.
        foreach (var index in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetIndexes()).Where(i => i.IsUnique))
        {
            index.SetDatabaseName(
                $"UQ_{index.DeclaringEntityType.GetTableName()}_{string.Join('_', index.Properties.Select(p => p.Name))}");
        }
    }
}
