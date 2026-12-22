using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AcademicAdvising.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AcademicStandings",
                columns: table => new
                {
                    StandingCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    MinCgpa = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    MaxCreditLoad = table.Column<byte>(type: "tinyint", nullable: false),
                    MinCreditLoad = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)14),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicStandings", x => x.StandingCode);
                    table.CheckConstraint("CK_AcademicStandings_StandingCode", "[StandingCode] IN (N'Good', N'Warning', N'Probation')");
                });

            migrationBuilder.CreateTable(
                name: "Departments",
                columns: table => new
                {
                    DepartmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.DepartmentId);
                });

            migrationBuilder.CreateTable(
                name: "Divisions",
                columns: table => new
                {
                    DivisionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Divisions", x => x.DivisionId);
                });

            migrationBuilder.CreateTable(
                name: "GradeScales",
                columns: table => new
                {
                    GradeLetter = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MinPct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    MaxPct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    MinPoints = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    MaxPoints = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    IsPassing = table.Column<bool>(type: "bit", nullable: false),
                    CountsInGpa = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradeScales", x => x.GradeLetter);
                });

            migrationBuilder.CreateTable(
                name: "RequirementCategories",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DisplayOrder = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequirementCategories", x => x.CategoryId);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    RoleName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RoleLevel = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.RoleId);
                    table.CheckConstraint("CK_Roles_RoleName", "[RoleName] IN (N'Student', N'AcademicAdvisor', N'ProgramCoordinator', N'Admin')");
                });

            migrationBuilder.CreateTable(
                name: "Semesters",
                columns: table => new
                {
                    SemesterId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicYear = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    Term = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Planned"),
                    ResultsLocked = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Semesters", x => x.SemesterId);
                    table.CheckConstraint("CK_Semesters_Dates", "[EndDate] > [StartDate]");
                    table.CheckConstraint("CK_Semesters_Status", "[Status] IN (N'Planned', N'InProgress', N'Closed')");
                    table.CheckConstraint("CK_Semesters_Term", "[Term] IN (N'First', N'Second', N'Summer')");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    FullNameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FullNameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EmailVerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NotifyByEmail = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    MustChangePassword = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FailedLoginCount = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    LockedUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PhotoRef = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AlternateEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.CheckConstraint("CK_Users_Email", "[Email] LIKE N'%_@_%._%'");
                });

            migrationBuilder.CreateTable(
                name: "Programs",
                columns: table => new
                {
                    ProgramId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ProgramType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Single"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Programs", x => x.ProgramId);
                    table.CheckConstraint("CK_Programs_ProgramType", "[ProgramType] IN (N'Single', N'Double')");
                    table.ForeignKey(
                        name: "FK_Programs_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "DepartmentId");
                });

            migrationBuilder.CreateTable(
                name: "RiskDetectionRuns",
                columns: table => new
                {
                    RunId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TriggerType = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    FinishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StudentsEvaluated = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    RisksCreated = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    RisksResolved = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RiskDetectionRuns", x => x.RunId);
                    table.CheckConstraint("CK_RiskDetectionRuns_TriggerType", "[TriggerType] IN (N'Scheduled', N'GradePosted', N'SemesterClose', N'Manual')");
                    table.ForeignKey(
                        name: "FK_RiskDetectionRuns_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                });

            migrationBuilder.CreateTable(
                name: "Advisors",
                columns: table => new
                {
                    AdvisorId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    AcademicTitle = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    OfficeHours = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OfficeLocation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Advisors", x => x.AdvisorId);
                    table.ForeignKey(
                        name: "FK_Advisors_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "DepartmentId");
                    table.ForeignKey(
                        name: "FK_Advisors_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    AuditLogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AffectedUserId = table.Column<int>(type: "int", nullable: true),
                    ActionCategory = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Admin"),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CorrelationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OldValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.AuditLogId);
                    table.CheckConstraint("CK_AuditLogs_ActionCategory", "[ActionCategory] IN (N'ViewDelegated', N'OnBehalf', N'PlanChange', N'Override', N'Admin', N'Grades', N'Coursework', N'Attendance', N'Publish')");
                    table.ForeignKey(
                        name: "FK_AuditLogs_Users_AffectedUserId",
                        column: x => x.AffectedUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_AuditLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    RefreshTokenId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.RefreshTokenId);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "RegistrationPeriods",
                columns: table => new
                {
                    PeriodId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    PeriodType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ScheduledOpenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ScheduledCloseAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    State = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Scheduled"),
                    MinCredits = table.Column<byte>(type: "tinyint", nullable: true),
                    MaxCredits = table.Column<byte>(type: "tinyint", nullable: true),
                    MaxCourses = table.Column<byte>(type: "tinyint", nullable: true),
                    OpenedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationPeriods", x => x.PeriodId);
                    table.CheckConstraint("CK_RegistrationPeriods_PeriodType", "[PeriodType] IN (N'Regular', N'Late', N'AddDrop', N'Summer')");
                    table.CheckConstraint("CK_RegistrationPeriods_State", "[State] IN (N'Scheduled', N'Open', N'Closed')");
                    table.CheckConstraint("CK_RegistrationPeriods_Window", "[ScheduledCloseAt] > [ScheduledOpenAt]");
                    table.ForeignKey(
                        name: "FK_RegistrationPeriods_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_RegistrationPeriods_Users_OpenedByUserId",
                        column: x => x.OpenedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRoles_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "RoleId");
                    table.ForeignKey(
                        name: "FK_UserRoles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "AcademicRules",
                columns: table => new
                {
                    RuleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RuleCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProgramId = table.Column<int>(type: "int", nullable: true),
                    EffectiveFromSemesterId = table.Column<int>(type: "int", nullable: true),
                    ValueType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    RuleValue = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SourceRef = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsOfficial = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicRules", x => x.RuleId);
                    table.CheckConstraint("CK_AcademicRules_ValueType", "[ValueType] IN (N'int', N'decimal', N'string', N'bool')");
                    table.ForeignKey(
                        name: "FK_AcademicRules_Programs_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programs",
                        principalColumn: "ProgramId");
                    table.ForeignKey(
                        name: "FK_AcademicRules_Semesters_EffectiveFromSemesterId",
                        column: x => x.EffectiveFromSemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                });

            migrationBuilder.CreateTable(
                name: "GradePublications",
                columns: table => new
                {
                    PublicationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    ProgramId = table.Column<int>(type: "int", nullable: true),
                    ResultType = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PublishedByUserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradePublications", x => x.PublicationId);
                    table.CheckConstraint("CK_GradePublications_ResultType", "[ResultType] IN (N'Midterm', N'Coursework', N'Final', N'SemesterGpa', N'CumulativeGpa')");
                    table.ForeignKey(
                        name: "FK_GradePublications_Programs_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programs",
                        principalColumn: "ProgramId");
                    table.ForeignKey(
                        name: "FK_GradePublications_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_GradePublications_Users_PublishedByUserId",
                        column: x => x.PublishedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "ProgramDivisions",
                columns: table => new
                {
                    DivisionId = table.Column<int>(type: "int", nullable: false),
                    ProgramId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramDivisions", x => new { x.DivisionId, x.ProgramId });
                    table.ForeignKey(
                        name: "FK_ProgramDivisions_Divisions_DivisionId",
                        column: x => x.DivisionId,
                        principalTable: "Divisions",
                        principalColumn: "DivisionId");
                    table.ForeignKey(
                        name: "FK_ProgramDivisions_Programs_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programs",
                        principalColumn: "ProgramId");
                });

            migrationBuilder.CreateTable(
                name: "Students",
                columns: table => new
                {
                    StudentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    NationalId = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    StudentNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DivisionId = table.Column<int>(type: "int", nullable: false),
                    AcademicLevel = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    ProgramId = table.Column<int>(type: "int", nullable: true),
                    AdmissionSemesterId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false, defaultValue: "Active"),
                    GraduationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Gender = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Nationality = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Students", x => x.StudentId);
                    table.CheckConstraint("CK_Students_AcademicLevel", "[AcademicLevel] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_Students_Gender", "[Gender] IN (N'Male', N'Female')");
                    table.CheckConstraint("CK_Students_NationalId", "LEN([NationalId]) = 14");
                    table.CheckConstraint("CK_Students_Status", "[Status] IN (N'Active', N'Suspended', N'Dismissed', N'Graduated', N'Cancelled')");
                    table.ForeignKey(
                        name: "FK_Students_Divisions_DivisionId",
                        column: x => x.DivisionId,
                        principalTable: "Divisions",
                        principalColumn: "DivisionId");
                    table.ForeignKey(
                        name: "FK_Students_Programs_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programs",
                        principalColumn: "ProgramId");
                    table.ForeignKey(
                        name: "FK_Students_Semesters_AdmissionSemesterId",
                        column: x => x.AdmissionSemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_Students_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "StudyPlans",
                columns: table => new
                {
                    StudyPlanId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgramId = table.Column<int>(type: "int", nullable: true),
                    PlanName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DivisionId = table.Column<int>(type: "int", nullable: true),
                    VersionNo = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    RegulationRef = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EffectiveFromSemesterId = table.Column<int>(type: "int", nullable: false),
                    EffectiveToSemesterId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Draft"),
                    TotalRequiredCredits = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)146),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyPlans", x => x.StudyPlanId);
                    table.CheckConstraint("CK_StudyPlans_OneOwner", "([ProgramId] IS NULL AND [DivisionId] IS NOT NULL) OR ([ProgramId] IS NOT NULL AND [DivisionId] IS NULL)");
                    table.CheckConstraint("CK_StudyPlans_Status", "[Status] IN (N'Draft', N'Active', N'Retired')");
                    table.ForeignKey(
                        name: "FK_StudyPlans_Divisions_DivisionId",
                        column: x => x.DivisionId,
                        principalTable: "Divisions",
                        principalColumn: "DivisionId");
                    table.ForeignKey(
                        name: "FK_StudyPlans_Programs_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programs",
                        principalColumn: "ProgramId");
                    table.ForeignKey(
                        name: "FK_StudyPlans_Semesters_EffectiveFromSemesterId",
                        column: x => x.EffectiveFromSemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_StudyPlans_Semesters_EffectiveToSemesterId",
                        column: x => x.EffectiveToSemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                });

            migrationBuilder.CreateTable(
                name: "Courses",
                columns: table => new
                {
                    CourseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TitleAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TitleEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreditHours = table.Column<byte>(type: "tinyint", nullable: false),
                    CourseScope = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false, defaultValue: "Department"),
                    LectureHours = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    PracticalHours = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    CourseLevel = table.Column<byte>(type: "tinyint", nullable: false),
                    DefaultTermParity = table.Column<byte>(type: "tinyint", nullable: true),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    DescriptionAr = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LearningOutcomes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CoordinatorAdvisorId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Courses", x => x.CourseId);
                    table.CheckConstraint("CK_Courses_CourseLevel", "[CourseLevel] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_Courses_CourseScope", "[CourseScope] IN (N'Department', N'College', N'University')");
                    table.CheckConstraint("CK_Courses_DefaultTermParity", "[DefaultTermParity] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_Courses_Advisors_CoordinatorAdvisorId",
                        column: x => x.CoordinatorAdvisorId,
                        principalTable: "Advisors",
                        principalColumn: "AdvisorId");
                    table.ForeignKey(
                        name: "FK_Courses_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "DepartmentId");
                });

            migrationBuilder.CreateTable(
                name: "AcademicRisks",
                columns: table => new
                {
                    RiskId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    RiskType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ScopeKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: ""),
                    Severity = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "New"),
                    MetricName = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MetricValue = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    ReasonText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RecommendedNextStep = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FirstDetectedRunId = table.Column<long>(type: "bigint", nullable: false),
                    LastEvaluatedRunId = table.Column<long>(type: "bigint", nullable: false),
                    OccurrenceCount = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    DetectedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicRisks", x => x.RiskId);
                    table.CheckConstraint("CK_AcademicRisks_ResolvedAt", "[Status] <> N'Resolved' OR [ResolvedAt] IS NOT NULL");
                    table.CheckConstraint("CK_AcademicRisks_RiskType", "[RiskType] IN (N'LOW_CGPA', N'WARNING_STATUS', N'REPEATED_FAILURE', N'MISSING_PREREQ', N'BEHIND_PLAN', N'LOW_MIDTERM', N'HIGH_ABSENCE', N'DISMISSAL_RISK')");
                    table.CheckConstraint("CK_AcademicRisks_Severity", "[Severity] IN (N'Low', N'Medium', N'High')");
                    table.CheckConstraint("CK_AcademicRisks_Status", "[Status] IN (N'New', N'Ongoing', N'Escalated', N'Resolved')");
                    table.ForeignKey(
                        name: "FK_AcademicRisks_RiskDetectionRuns_FirstDetectedRunId",
                        column: x => x.FirstDetectedRunId,
                        principalTable: "RiskDetectionRuns",
                        principalColumn: "RunId");
                    table.ForeignKey(
                        name: "FK_AcademicRisks_RiskDetectionRuns_LastEvaluatedRunId",
                        column: x => x.LastEvaluatedRunId,
                        principalTable: "RiskDetectionRuns",
                        principalColumn: "RunId");
                    table.ForeignKey(
                        name: "FK_AcademicRisks_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_AcademicRisks_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                });

            migrationBuilder.CreateTable(
                name: "AdvisorAssignments",
                columns: table => new
                {
                    AssignmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AdvisorId = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    AssignedByUserId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdvisorAssignments", x => x.AssignmentId);
                    table.ForeignKey(
                        name: "FK_AdvisorAssignments_Advisors_AdvisorId",
                        column: x => x.AdvisorId,
                        principalTable: "Advisors",
                        principalColumn: "AdvisorId");
                    table.ForeignKey(
                        name: "FK_AdvisorAssignments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_AdvisorAssignments_Users_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "CourseRecommendationSets",
                columns: table => new
                {
                    SetId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Active"),
                    GeneratedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseRecommendationSets", x => x.SetId);
                    table.CheckConstraint("CK_CourseRecommendationSets_Status", "[Status] IN (N'Active', N'Superseded', N'Cancelled')");
                    table.ForeignKey(
                        name: "FK_CourseRecommendationSets_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_CourseRecommendationSets_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_CourseRecommendationSets_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "RegistrationRequests",
                columns: table => new
                {
                    RequestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    PeriodId = table.Column<int>(type: "int", nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Self"),
                    ActingUserId = table.Column<int>(type: "int", nullable: false),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AssistReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false, defaultValue: "Draft"),
                    TotalCreditsAtSubmission = table.Column<byte>(type: "tinyint", nullable: true),
                    CgpaAtSubmission = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationRequests", x => x.RequestId);
                    table.CheckConstraint("CK_RegistrationRequests_AssistReason", "[Mode] <> N'Assisted' OR [AssistReason] IS NOT NULL");
                    table.CheckConstraint("CK_RegistrationRequests_ConfirmedAt", "[Status] <> N'Confirmed' OR [ConfirmedAt] IS NOT NULL");
                    table.CheckConstraint("CK_RegistrationRequests_Mode", "[Mode] IN (N'Self', N'Assisted')");
                    table.CheckConstraint("CK_RegistrationRequests_Status", "[Status] IN (N'Draft', N'Confirmed', N'Cancelled')");
                    table.ForeignKey(
                        name: "FK_RegistrationRequests_RegistrationPeriods_PeriodId",
                        column: x => x.PeriodId,
                        principalTable: "RegistrationPeriods",
                        principalColumn: "PeriodId");
                    table.ForeignKey(
                        name: "FK_RegistrationRequests_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_RegistrationRequests_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_RegistrationRequests_Users_ActingUserId",
                        column: x => x.ActingUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "RuleOverrides",
                columns: table => new
                {
                    OverrideId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    RuleCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DecisionRef = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GrantedByUserId = table.Column<int>(type: "int", nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleOverrides", x => x.OverrideId);
                    table.CheckConstraint("CK_RuleOverrides_Status", "[Status] IN (N'Active', N'Used', N'Revoked', N'Expired')");
                    table.ForeignKey(
                        name: "FK_RuleOverrides_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_RuleOverrides_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_RuleOverrides_Users_GrantedByUserId",
                        column: x => x.GrantedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "StudentProgramChoices",
                columns: table => new
                {
                    ChoiceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    ProgramId = table.Column<int>(type: "int", nullable: false),
                    PreferenceOrder = table.Column<byte>(type: "tinyint", nullable: false),
                    RoundSemesterId = table.Column<int>(type: "int", nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false, defaultValue: "Pending"),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentProgramChoices", x => x.ChoiceId);
                    table.CheckConstraint("CK_StudentProgramChoices_Outcome", "[Outcome] IN (N'Pending', N'Assigned', N'NotAssigned')");
                    table.CheckConstraint("CK_StudentProgramChoices_PreferenceOrder", "[PreferenceOrder] BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "FK_StudentProgramChoices_Programs_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programs",
                        principalColumn: "ProgramId");
                    table.ForeignKey(
                        name: "FK_StudentProgramChoices_Semesters_RoundSemesterId",
                        column: x => x.RoundSemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_StudentProgramChoices_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                });

            migrationBuilder.CreateTable(
                name: "StudentSemesterSummaries",
                columns: table => new
                {
                    SummaryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    SemesterGpa = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    CumulativeGpa = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    TermAttemptedCredits = table.Column<short>(type: "smallint", nullable: false),
                    TermEarnedCredits = table.Column<short>(type: "smallint", nullable: false),
                    CumulativeEarnedCredits = table.Column<short>(type: "smallint", nullable: false),
                    AcademicLevel = table.Column<byte>(type: "tinyint", nullable: false),
                    CumulativeAttemptedCredits = table.Column<short>(type: "smallint", nullable: false),
                    StandingCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CalculatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentSemesterSummaries", x => x.SummaryId);
                    table.CheckConstraint("CK_StudentSemesterSummaries_StandingCode", "[StandingCode] IN (N'Good', N'Warning', N'Probation')");
                    table.ForeignKey(
                        name: "FK_StudentSemesterSummaries_AcademicStandings_StandingCode",
                        column: x => x.StandingCode,
                        principalTable: "AcademicStandings",
                        principalColumn: "StandingCode");
                    table.ForeignKey(
                        name: "FK_StudentSemesterSummaries_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_StudentSemesterSummaries_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                });

            migrationBuilder.CreateTable(
                name: "GraduationRequirements",
                columns: table => new
                {
                    StudyPlanId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    MinCredits = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GraduationRequirements", x => new { x.StudyPlanId, x.CategoryId });
                    table.ForeignKey(
                        name: "FK_GraduationRequirements_RequirementCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "RequirementCategories",
                        principalColumn: "CategoryId");
                    table.ForeignKey(
                        name: "FK_GraduationRequirements_StudyPlans_StudyPlanId",
                        column: x => x.StudyPlanId,
                        principalTable: "StudyPlans",
                        principalColumn: "StudyPlanId");
                });

            migrationBuilder.CreateTable(
                name: "PlanElectiveGroups",
                columns: table => new
                {
                    ElectiveGroupId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudyPlanId = table.Column<int>(type: "int", nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RequiredCredits = table.Column<byte>(type: "tinyint", nullable: false),
                    RequiredCourses = table.Column<byte>(type: "tinyint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanElectiveGroups", x => x.ElectiveGroupId);
                    table.ForeignKey(
                        name: "FK_PlanElectiveGroups_StudyPlans_StudyPlanId",
                        column: x => x.StudyPlanId,
                        principalTable: "StudyPlans",
                        principalColumn: "StudyPlanId");
                });

            migrationBuilder.CreateTable(
                name: "StudentStudyPlans",
                columns: table => new
                {
                    StudentStudyPlanId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    StudyPlanId = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentStudyPlans", x => x.StudentStudyPlanId);
                    table.ForeignKey(
                        name: "FK_StudentStudyPlans_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_StudentStudyPlans_StudyPlans_StudyPlanId",
                        column: x => x.StudyPlanId,
                        principalTable: "StudyPlans",
                        principalColumn: "StudyPlanId");
                });

            migrationBuilder.CreateTable(
                name: "CourseOfferings",
                columns: table => new
                {
                    OfferingId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Capacity = table.Column<int>(type: "int", nullable: true),
                    PlannedSessions = table.Column<short>(type: "smallint", nullable: true),
                    SummerOnlyForRetake = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    InstructorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseOfferings", x => x.OfferingId);
                    table.UniqueConstraint("AK_CourseOfferings_OfferingId_CourseId_SemesterId", x => new { x.OfferingId, x.CourseId, x.SemesterId });
                    table.ForeignKey(
                        name: "FK_CourseOfferings_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                    table.ForeignKey(
                        name: "FK_CourseOfferings_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                });

            migrationBuilder.CreateTable(
                name: "CoursePrerequisites",
                columns: table => new
                {
                    PrerequisiteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    PrerequisiteCourseId = table.Column<int>(type: "int", nullable: false),
                    EffectiveFromSemesterId = table.Column<int>(type: "int", nullable: false),
                    EffectiveToSemesterId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoursePrerequisites", x => x.PrerequisiteId);
                    table.CheckConstraint("CK_CoursePrerequisites_NotSelf", "[CourseId] <> [PrerequisiteCourseId]");
                    table.ForeignKey(
                        name: "FK_CoursePrerequisites_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                    table.ForeignKey(
                        name: "FK_CoursePrerequisites_Courses_PrerequisiteCourseId",
                        column: x => x.PrerequisiteCourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                    table.ForeignKey(
                        name: "FK_CoursePrerequisites_Semesters_EffectiveFromSemesterId",
                        column: x => x.EffectiveFromSemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_CoursePrerequisites_Semesters_EffectiveToSemesterId",
                        column: x => x.EffectiveToSemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                });

            migrationBuilder.CreateTable(
                name: "AcademicWarnings",
                columns: table => new
                {
                    WarningId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    WarningNumber = table.Column<byte>(type: "tinyint", nullable: false),
                    RiskId = table.Column<long>(type: "bigint", nullable: true),
                    ReasonCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CgpaAtIssue = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false, defaultValue: "Active"),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    IssuedByUserId = table.Column<int>(type: "int", nullable: true),
                    ResolvedSemesterId = table.Column<int>(type: "int", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolutionNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicWarnings", x => x.WarningId);
                    table.CheckConstraint("CK_AcademicWarnings_ReasonCode", "[ReasonCode] IN (N'LowCgpa', N'Other')");
                    table.CheckConstraint("CK_AcademicWarnings_Status", "[Status] IN (N'Active', N'Resolved', N'Cancelled')");
                    table.CheckConstraint("CK_AcademicWarnings_WarningNumber", "[WarningNumber] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_AcademicWarnings_AcademicRisks_RiskId",
                        column: x => x.RiskId,
                        principalTable: "AcademicRisks",
                        principalColumn: "RiskId");
                    table.ForeignKey(
                        name: "FK_AcademicWarnings_Semesters_ResolvedSemesterId",
                        column: x => x.ResolvedSemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_AcademicWarnings_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_AcademicWarnings_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_AcademicWarnings_Users_IssuedByUserId",
                        column: x => x.IssuedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "AdvisingMeetings",
                columns: table => new
                {
                    MeetingId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AdvisorId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: true),
                    RequestedByUserId = table.Column<int>(type: "int", nullable: false),
                    Topic = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RiskId = table.Column<long>(type: "bigint", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false, defaultValue: "Requested"),
                    ScheduledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MeetingMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdvisingMeetings", x => x.MeetingId);
                    table.CheckConstraint("CK_AdvisingMeetings_MeetingMode", "[MeetingMode] IN (N'InPerson', N'Online')");
                    table.CheckConstraint("CK_AdvisingMeetings_Status", "[Status] IN (N'Requested', N'Scheduled', N'Completed', N'Cancelled', N'NoShow')");
                    table.ForeignKey(
                        name: "FK_AdvisingMeetings_AcademicRisks_RiskId",
                        column: x => x.RiskId,
                        principalTable: "AcademicRisks",
                        principalColumn: "RiskId");
                    table.ForeignKey(
                        name: "FK_AdvisingMeetings_Advisors_AdvisorId",
                        column: x => x.AdvisorId,
                        principalTable: "Advisors",
                        principalColumn: "AdvisorId");
                    table.ForeignKey(
                        name: "FK_AdvisingMeetings_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_AdvisingMeetings_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_AdvisingMeetings_Users_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    NotificationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    DeliveryStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Pending"),
                    ToEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AttemptCount = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    LastAttemptAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DedupKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    RiskId = table.Column<long>(type: "bigint", nullable: true),
                    AbsenceEventId = table.Column<long>(type: "bigint", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RelatedEntity = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RelatedEntityId = table.Column<int>(type: "int", nullable: true),
                    IsRead = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.NotificationId);
                    table.CheckConstraint("CK_Notifications_Category", "[Category] IN (N'RISK', N'WARNING', N'IMPROVEMENT_PLAN', N'RECOMMENDATION', N'REGISTRATION', N'STREAMING', N'MEETING', N'RESULTS', N'ABSENCE', N'COURSE_ASSIGNMENT', N'SYSTEM')");
                    table.CheckConstraint("CK_Notifications_Channel", "[Channel] IN (N'InApp', N'Email')");
                    table.CheckConstraint("CK_Notifications_DeliveryStatus", "[DeliveryStatus] IN (N'Pending', N'Sent', N'Failed', N'Skipped')");
                    table.ForeignKey(
                        name: "FK_Notifications_AcademicRisks_RiskId",
                        column: x => x.RiskId,
                        principalTable: "AcademicRisks",
                        principalColumn: "RiskId");
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "CourseRecommendationItems",
                columns: table => new
                {
                    RecItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SetId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Priority = table.Column<byte>(type: "tinyint", nullable: false),
                    ReasonCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReasonText = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseRecommendationItems", x => x.RecItemId);
                    table.CheckConstraint("CK_CourseRecommendationItems_Kind", "[Kind] IN (N'Mandatory', N'Elective', N'Retake', N'Prerequisite', N'Summer', N'Improvement')");
                    table.ForeignKey(
                        name: "FK_CourseRecommendationItems_CourseRecommendationSets_SetId",
                        column: x => x.SetId,
                        principalTable: "CourseRecommendationSets",
                        principalColumn: "SetId");
                    table.ForeignKey(
                        name: "FK_CourseRecommendationItems_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                });

            migrationBuilder.CreateTable(
                name: "StudyPlanCourses",
                columns: table => new
                {
                    StudyPlanId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ElectiveGroupId = table.Column<int>(type: "int", nullable: true),
                    RecommendedLevel = table.Column<byte>(type: "tinyint", nullable: true),
                    RecommendedTerm = table.Column<byte>(type: "tinyint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyPlanCourses", x => new { x.StudyPlanId, x.CourseId });
                    table.CheckConstraint("CK_StudyPlanCourses_RecommendedLevel", "[RecommendedLevel] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_StudyPlanCourses_RecommendedTerm", "[RecommendedTerm] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_StudyPlanCourses_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                    table.ForeignKey(
                        name: "FK_StudyPlanCourses_PlanElectiveGroups_ElectiveGroupId",
                        column: x => x.ElectiveGroupId,
                        principalTable: "PlanElectiveGroups",
                        principalColumn: "ElectiveGroupId");
                    table.ForeignKey(
                        name: "FK_StudyPlanCourses_RequirementCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "RequirementCategories",
                        principalColumn: "CategoryId");
                    table.ForeignKey(
                        name: "FK_StudyPlanCourses_StudyPlans_StudyPlanId",
                        column: x => x.StudyPlanId,
                        principalTable: "StudyPlans",
                        principalColumn: "StudyPlanId");
                });

            migrationBuilder.CreateTable(
                name: "ImprovementPlans",
                columns: table => new
                {
                    ImprovementPlanId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    WarningId = table.Column<int>(type: "int", nullable: true),
                    RiskId = table.Column<long>(type: "bigint", nullable: true),
                    Rationale = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AdvisorId = table.Column<int>(type: "int", nullable: false),
                    Goals = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false, defaultValue: "Active"),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TargetDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OutcomeNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImprovementPlans", x => x.ImprovementPlanId);
                    table.CheckConstraint("CK_ImprovementPlans_Cause", "[RiskId] IS NOT NULL OR [WarningId] IS NOT NULL");
                    table.CheckConstraint("CK_ImprovementPlans_Status", "[Status] IN (N'Active', N'Completed', N'Cancelled')");
                    table.ForeignKey(
                        name: "FK_ImprovementPlans_AcademicRisks_RiskId",
                        column: x => x.RiskId,
                        principalTable: "AcademicRisks",
                        principalColumn: "RiskId");
                    table.ForeignKey(
                        name: "FK_ImprovementPlans_AcademicWarnings_WarningId",
                        column: x => x.WarningId,
                        principalTable: "AcademicWarnings",
                        principalColumn: "WarningId");
                    table.ForeignKey(
                        name: "FK_ImprovementPlans_Advisors_AdvisorId",
                        column: x => x.AdvisorId,
                        principalTable: "Advisors",
                        principalColumn: "AdvisorId");
                    table.ForeignKey(
                        name: "FK_ImprovementPlans_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                });

            migrationBuilder.CreateTable(
                name: "AdvisingNotes",
                columns: table => new
                {
                    NoteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AdvisorId = table.Column<int>(type: "int", nullable: false),
                    MeetingId = table.Column<int>(type: "int", nullable: true),
                    NoteText = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsVisibleToStudent = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdvisingNotes", x => x.NoteId);
                    table.ForeignKey(
                        name: "FK_AdvisingNotes_AdvisingMeetings_MeetingId",
                        column: x => x.MeetingId,
                        principalTable: "AdvisingMeetings",
                        principalColumn: "MeetingId");
                    table.ForeignKey(
                        name: "FK_AdvisingNotes_Advisors_AdvisorId",
                        column: x => x.AdvisorId,
                        principalTable: "Advisors",
                        principalColumn: "AdvisorId");
                    table.ForeignKey(
                        name: "FK_AdvisingNotes_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                });

            migrationBuilder.CreateTable(
                name: "RegistrationRequestItems",
                columns: table => new
                {
                    ItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    SourceRecItemId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationRequestItems", x => x.ItemId);
                    table.ForeignKey(
                        name: "FK_RegistrationRequestItems_CourseRecommendationItems_SourceRecItemId",
                        column: x => x.SourceRecItemId,
                        principalTable: "CourseRecommendationItems",
                        principalColumn: "RecItemId");
                    table.ForeignKey(
                        name: "FK_RegistrationRequestItems_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                    table.ForeignKey(
                        name: "FK_RegistrationRequestItems_RegistrationRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "RegistrationRequests",
                        principalColumn: "RequestId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImprovementPlanItems",
                columns: table => new
                {
                    PlanItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImprovementPlanId = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: true),
                    TargetSemesterId = table.Column<int>(type: "int", nullable: true),
                    ReasonText = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ChangeType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImprovementPlanItems", x => x.PlanItemId);
                    table.CheckConstraint("CK_ImprovementPlanItems_ActionType", "[ActionType] IN (N'RepeatCourse', N'PrioritizePrereq', N'SummerCourse', N'AdjustLoad', N'OptionalMeeting', N'Other')");
                    table.CheckConstraint("CK_ImprovementPlanItems_ChangeType", "[ChangeType] IN (N'Added', N'Removed')");
                    table.ForeignKey(
                        name: "FK_ImprovementPlanItems_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                    table.ForeignKey(
                        name: "FK_ImprovementPlanItems_ImprovementPlans_ImprovementPlanId",
                        column: x => x.ImprovementPlanId,
                        principalTable: "ImprovementPlans",
                        principalColumn: "ImprovementPlanId");
                    table.ForeignKey(
                        name: "FK_ImprovementPlanItems_Semesters_TargetSemesterId",
                        column: x => x.TargetSemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                });

            migrationBuilder.CreateTable(
                name: "Enrollments",
                columns: table => new
                {
                    EnrollmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    OfferingId = table.Column<int>(type: "int", nullable: true),
                    RegistrationRequestItemId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false, defaultValue: "Registered"),
                    GradeLetter = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CreditHoursAtEnrollment = table.Column<byte>(type: "tinyint", nullable: false),
                    RegistrationMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Self"),
                    RegisteredByUserId = table.Column<int>(type: "int", nullable: false),
                    OverrideId = table.Column<int>(type: "int", nullable: true),
                    PracticalScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    FinalWrittenScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    TotalScorePct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    GradePoints = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    AttemptNo = table.Column<byte>(type: "tinyint", nullable: false),
                    GradeEnteredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SectionCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enrollments", x => x.EnrollmentId);
                    table.CheckConstraint("CK_Enrollments_Grade", "([Status] IN (N'Completed', N'Deprived') AND [GradeLetter] IS NOT NULL) OR ([Status] IN (N'Registered', N'Dropped') AND [GradeLetter] IS NULL)");
                    table.CheckConstraint("CK_Enrollments_Offering", "[OfferingId] IS NOT NULL OR [RegistrationMode] = N'Exempted'");
                    table.CheckConstraint("CK_Enrollments_RegistrationMode", "[RegistrationMode] IN (N'Self', N'Assisted', N'Override', N'Exempted')");
                    table.CheckConstraint("CK_Enrollments_Status", "[Status] IN (N'Registered', N'Completed', N'Dropped', N'Deprived')");
                    table.ForeignKey(
                        name: "FK_Enrollments_CourseOfferings_OfferingId_CourseId_SemesterId",
                        columns: x => new { x.OfferingId, x.CourseId, x.SemesterId },
                        principalTable: "CourseOfferings",
                        principalColumns: new[] { "OfferingId", "CourseId", "SemesterId" });
                    table.ForeignKey(
                        name: "FK_Enrollments_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                    table.ForeignKey(
                        name: "FK_Enrollments_GradeScales_GradeLetter",
                        column: x => x.GradeLetter,
                        principalTable: "GradeScales",
                        principalColumn: "GradeLetter");
                    table.ForeignKey(
                        name: "FK_Enrollments_RegistrationRequestItems_RegistrationRequestItemId",
                        column: x => x.RegistrationRequestItemId,
                        principalTable: "RegistrationRequestItems",
                        principalColumn: "ItemId");
                    table.ForeignKey(
                        name: "FK_Enrollments_RuleOverrides_OverrideId",
                        column: x => x.OverrideId,
                        principalTable: "RuleOverrides",
                        principalColumn: "OverrideId");
                    table.ForeignKey(
                        name: "FK_Enrollments_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "SemesterId");
                    table.ForeignKey(
                        name: "FK_Enrollments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_Enrollments_Users_RegisteredByUserId",
                        column: x => x.RegisteredByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "RegistrationValidationResults",
                columns: table => new
                {
                    ValidationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: true),
                    RuleCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ValidatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationValidationResults", x => x.ValidationId);
                    table.CheckConstraint("CK_RegistrationValidationResults_Severity", "[Severity] IN (N'Pass', N'Warning', N'Fail')");
                    table.ForeignKey(
                        name: "FK_RegistrationValidationResults_RegistrationRequestItems_ItemId",
                        column: x => x.ItemId,
                        principalTable: "RegistrationRequestItems",
                        principalColumn: "ItemId");
                    table.ForeignKey(
                        name: "FK_RegistrationValidationResults_RegistrationRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "RegistrationRequests",
                        principalColumn: "RequestId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "AcademicRules",
                columns: new[] { "RuleId", "CreatedAt", "Description", "EffectiveFromSemesterId", "IsActive", "IsOfficial", "ProgramId", "RuleCode", "RuleValue", "SourceRef", "UpdatedAt", "ValueType" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MIN_CREDIT_LOAD", "14", "Art.14", null, "int" },
                    { 2, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MAX_CREDIT_LOAD", "19", "Art.14", null, "int" },
                    { 3, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MAX_CREDIT_LOAD_LOW_CGPA", "14", "Art.14", null, "int" },
                    { 4, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "PROBATION_CREDIT_LOAD", "14", "Art.22", null, "int" },
                    { 5, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "LAST_SEMESTER_EXTRA_CREDITS", "3", "Art.14", null, "int" },
                    { 6, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "SUMMER_MAX_CREDITS", "6", "Art.6", null, "int" },
                    { 7, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "LOW_CGPA_THRESHOLD", "1.0", "Art.22", null, "decimal" },
                    { 8, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MIN_CGPA_GRADUATION", "1.0", "Art.20", null, "decimal" },
                    { 9, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "HONORS_CGPA", "3.0", "Art.21", null, "decimal" },
                    { 10, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "TOTAL_CREDITS", "146", "Art.9", null, "int" },
                    { 11, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "UNIVERSITY_CREDITS", "8", "Art.9", null, "int" },
                    { 12, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "COLLEGE_CREDITS", "30", "Art.9", null, "int" },
                    { 13, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MAJOR_CREDITS", "108", "Art.9", null, "int" },
                    { 14, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "LEVEL2_MIN_COURSES", "8", "Art.10", null, "int" },
                    { 15, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "LEVEL2_MIN_CREDITS", "24", "Art.10", null, "int" },
                    { 16, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "LEVEL3_MIN_COURSES", "10", "Art.10", null, "int" },
                    { 17, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "LEVEL3_MIN_CREDITS", "30", "Art.10", null, "int" },
                    { 18, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "LEVEL4_MIN_COURSES", "10", "Art.10", null, "int" },
                    { 19, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "LEVEL4_MIN_CREDITS", "30", "Art.10", null, "int" },
                    { 20, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MIN_PASS_TOTAL_PCT", "60", "Art.19", null, "int" },
                    { 21, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MIN_PASS_FINAL_THEORY_PCT", "30", "Art.19", null, "int" },
                    { 22, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "ADD_DROP_LAST_WEEK", "1", "Art.15", null, "int" },
                    { 23, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MIDTERM_WEEK", "7", "Art.18", null, "int" },
                    { 24, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MAX_SUSPENSION_SEMESTERS", "4", "Art.10", null, "int" },
                    { 25, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "MAX_ABSENCE_SEMESTERS", "2", "Art.10", null, "int" },
                    { 26, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, null, "MAX_STREAMING_PREFERENCES", "10", "OWNER", null, "int" },
                    { 27, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, null, "STREAMING_CAPACITY", "60", "OWNER", null, "int" },
                    { 28, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, null, "IMPROVEMENT_PLAN_MAX_COURSES", "2", "OWNER", null, "int" },
                    { 29, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, null, "SUMMER_ONLY_FOR_RETAKE", "false", "ASSUMPTION", null, "bool" },
                    { 30, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, null, "CGPA_FAIL_COUNT_MODE", "FailOnce_PlusPass", "Art.20-2", null, "string" },
                    { 31, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, null, "RISK_CGPA_DROP_MARGIN", "0.30", "ASSUMPTION", null, "decimal" },
                    { 32, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, null, "RISK_REPEAT_FAIL_COUNT", "2", "ASSUMPTION", null, "int" }
                });

            migrationBuilder.InsertData(
                table: "AcademicStandings",
                columns: new[] { "StandingCode", "IsActive", "MaxCreditLoad", "MinCgpa", "MinCreditLoad", "NameAr", "NameEn" },
                values: new object[,]
                {
                    { "Good", true, (byte)19, 1.00m, (byte)14, "منتظم", "Good standing" },
                    { "Probation", true, (byte)14, 0m, (byte)14, "إنذار ثانٍ - مراقب أكاديمياً", "Second warning - on probation" },
                    { "Warning", true, (byte)14, 0m, (byte)14, "إنذار أول", "First warning" }
                });

            migrationBuilder.InsertData(
                table: "Departments",
                columns: new[] { "DepartmentId", "Code", "CreatedAt", "IsActive", "NameAr", "NameEn", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, "ر", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), true, "قسم الرياضيات", null, null },
                    { 2, "ف", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), true, "قسم الفيزياء", null, null },
                    { 3, "ك", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), true, "قسم الكيمياء", null, null },
                    { 4, "ن", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), true, "قسم النبات", null, null },
                    { 5, "ح", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), true, "قسم علم الحيوان", null, null },
                    { 6, "ج", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), true, "قسم الجيولوجيا", null, null }
                });

            migrationBuilder.InsertData(
                table: "Divisions",
                columns: new[] { "DivisionId", "Code", "IsActive", "NameAr", "NameEn" },
                values: new object[,]
                {
                    { 1, "MATH", true, "شعبة الرياضيات", null },
                    { 2, "SCI", true, "شعبة العلوم", null }
                });

            migrationBuilder.InsertData(
                table: "GradeScales",
                columns: new[] { "GradeLetter", "CountsInGpa", "IsPassing", "MaxPct", "MaxPoints", "MinPct", "MinPoints", "NameAr" },
                values: new object[,]
                {
                    { "أ", true, true, 100m, 5.0m, 85m, 3.5m, "ممتاز" },
                    { "ب", true, true, 84m, 3.4m, 75m, 2.5m, "جيد جداً" },
                    { "ج", true, true, 74m, 2.4m, 65m, 1.5m, "جيد" },
                    { "د", true, true, 64m, 1.4m, 60m, 1.0m, "مقبول" },
                    { "ر", true, false, null, 0m, null, 0m, "راسب" },
                    { "غ", true, false, null, 0m, null, 0m, "راسب" },
                    { "مح", true, false, null, 0m, null, 0m, "محروم" }
                });

            migrationBuilder.InsertData(
                table: "RequirementCategories",
                columns: new[] { "CategoryId", "Code", "DisplayOrder", "NameAr", "NameEn" },
                values: new object[,]
                {
                    { 1, "UNIV", (byte)1, "متطلبات الجامعة", "University requirements" },
                    { 2, "COLL", (byte)2, "متطلبات الكلية", "College requirements" },
                    { 3, "MAJOR", (byte)3, "متطلبات التخصص", "Major requirements" },
                    { 4, "ELECT", (byte)4, "المقررات الاختيارية", "Elective courses" },
                    { 5, "GRADPROJ", (byte)5, "بحث التخرج", "Graduation research" }
                });

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "RoleId", "Description", "RoleLevel", "RoleName" },
                values: new object[,]
                {
                    { 1, "الطالب", (byte)1, "Student" },
                    { 2, "المرشد الأكاديمي", (byte)2, "AcademicAdvisor" },
                    { 3, "منسق البرنامج", (byte)3, "ProgramCoordinator" },
                    { 4, "مدير النظام", (byte)4, "Admin" }
                });

            migrationBuilder.InsertData(
                table: "Programs",
                columns: new[] { "ProgramId", "Code", "CreatedAt", "DepartmentId", "IsActive", "NameAr", "NameEn", "ProgramType", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, "ر", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "رياضيات", null, "Single", null },
                    { 2, "س", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "علوم حاسب", null, "Single", null },
                    { 3, "ر\\ص", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "رياضيات \\ إحصاء", null, "Double", null },
                    { 4, "ر\\س", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "رياضيات \\ علوم حاسب", null, "Double", null },
                    { 5, "ر\\ف", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "رياضيات \\ فيزياء", null, "Double", null },
                    { 6, "ف", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "فيزياء", null, "Single", null },
                    { 7, "ف\\فح", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "فيزياء \\ فيزياء حيوية", null, "Double", null },
                    { 8, "ف\\س", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "فيزياء \\ علوم حاسب", null, "Double", null },
                    { 9, "ف\\ك", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "فيزياء \\ كيمياء", null, "Double", null },
                    { 10, "ك", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "كيمياء", null, "Single", null },
                    { 11, "كح", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "كيمياء حيوية", null, "Single", null },
                    { 12, "ك\\كح", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "كيمياء \\ كيمياء حيوية", null, "Double", null },
                    { 13, "ك\\س", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "كيمياء \\ علوم حاسب", null, "Double", null },
                    { 14, "ن", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "نبات", null, "Single", null },
                    { 15, "م", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "ميكروبيولوجي", null, "Single", null },
                    { 16, "تح", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "تقنية حيوية", null, "Single", null },
                    { 17, "م\\ك", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "ميكروبيولوجي \\ كيمياء", null, "Double", null },
                    { 18, "ن\\ك", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "نبات \\ كيمياء", null, "Double", null },
                    { 19, "ح", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "علم الحيوان", null, "Single", null },
                    { 20, "ش", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "علم الحشرات", null, "Single", null },
                    { 21, "أم", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "استزراع مائي", null, "Single", null },
                    { 22, "ب", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "علوم بيئية", null, "Single", null },
                    { 23, "ح\\ك", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "حيوان \\ كيمياء", null, "Double", null },
                    { 24, "ش\\ك", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "حشرات \\ كيمياء", null, "Double", null },
                    { 25, "ج", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 6, true, "جيولوجيا", null, "Single", null },
                    { 26, "جف", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 6, true, "جيوفيزياء", null, "Single", null },
                    { 27, "بم", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 6, true, "جيولوجيا البترول والمياه", null, "Single", null },
                    { 28, "ج\\ك", new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), 6, true, "جيولوجيا \\ كيمياء", null, "Double", null }
                });

            migrationBuilder.InsertData(
                table: "ProgramDivisions",
                columns: new[] { "DivisionId", "ProgramId" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 1, 2 },
                    { 1, 3 },
                    { 1, 4 },
                    { 1, 5 },
                    { 1, 6 },
                    { 1, 7 },
                    { 1, 8 },
                    { 1, 9 },
                    { 1, 10 },
                    { 1, 13 },
                    { 2, 10 },
                    { 2, 11 },
                    { 2, 12 },
                    { 2, 13 },
                    { 2, 14 },
                    { 2, 15 },
                    { 2, 16 },
                    { 2, 17 },
                    { 2, 18 },
                    { 2, 19 },
                    { 2, 20 },
                    { 2, 21 },
                    { 2, 22 },
                    { 2, 23 },
                    { 2, 24 },
                    { 2, 25 },
                    { 2, 26 },
                    { 2, 27 },
                    { 2, 28 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AcademicRisks_FirstDetectedRunId",
                table: "AcademicRisks",
                column: "FirstDetectedRunId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicRisks_LastEvaluatedRunId",
                table: "AcademicRisks",
                column: "LastEvaluatedRunId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicRisks_SemesterId_Status_Severity",
                table: "AcademicRisks",
                columns: new[] { "SemesterId", "Status", "Severity" });

            migrationBuilder.CreateIndex(
                name: "IX_AcademicRisks_StudentId_Status",
                table: "AcademicRisks",
                columns: new[] { "StudentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UQ_AcademicRisks_StudentId_RiskType_ScopeKey",
                table: "AcademicRisks",
                columns: new[] { "StudentId", "RiskType", "ScopeKey" },
                unique: true,
                filter: "[Status] <> N'Resolved'");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicRules_EffectiveFromSemesterId",
                table: "AcademicRules",
                column: "EffectiveFromSemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicRules_ProgramId",
                table: "AcademicRules",
                column: "ProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicRules_RuleCode_IsActive",
                table: "AcademicRules",
                columns: new[] { "RuleCode", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_AcademicWarnings_IssuedByUserId",
                table: "AcademicWarnings",
                column: "IssuedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicWarnings_ResolvedSemesterId",
                table: "AcademicWarnings",
                column: "ResolvedSemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicWarnings_RiskId",
                table: "AcademicWarnings",
                column: "RiskId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicWarnings_SemesterId_Status",
                table: "AcademicWarnings",
                columns: new[] { "SemesterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AcademicWarnings_StudentId",
                table: "AcademicWarnings",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisingMeetings_AdvisorId_Status_ScheduledAt",
                table: "AdvisingMeetings",
                columns: new[] { "AdvisorId", "Status", "ScheduledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AdvisingMeetings_RequestedByUserId",
                table: "AdvisingMeetings",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisingMeetings_RiskId",
                table: "AdvisingMeetings",
                column: "RiskId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisingMeetings_SemesterId",
                table: "AdvisingMeetings",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisingMeetings_StudentId_ScheduledAt",
                table: "AdvisingMeetings",
                columns: new[] { "StudentId", "ScheduledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AdvisingNotes_AdvisorId",
                table: "AdvisingNotes",
                column: "AdvisorId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisingNotes_MeetingId",
                table: "AdvisingNotes",
                column: "MeetingId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisingNotes_StudentId",
                table: "AdvisingNotes",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorAssignments_AdvisorId_EffectiveTo",
                table: "AdvisorAssignments",
                columns: new[] { "AdvisorId", "EffectiveTo" });

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorAssignments_AssignedByUserId",
                table: "AdvisorAssignments",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorAssignments_StudentId_EffectiveFrom",
                table: "AdvisorAssignments",
                columns: new[] { "StudentId", "EffectiveFrom" });

            migrationBuilder.CreateIndex(
                name: "UQ_AdvisorAssignments_StudentId",
                table: "AdvisorAssignments",
                column: "StudentId",
                unique: true,
                filter: "[EffectiveTo] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Advisors_DepartmentId",
                table: "Advisors",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "UQ_Advisors_UserId",
                table: "Advisors",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_AffectedUserId_OccurredAt",
                table: "AuditLogs",
                columns: new[] { "AffectedUserId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityName_EntityId",
                table: "AuditLogs",
                columns: new[] { "EntityName", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseOfferings_SemesterId_IsActive",
                table: "CourseOfferings",
                columns: new[] { "SemesterId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "UQ_CourseOfferings_CourseId_SemesterId",
                table: "CourseOfferings",
                columns: new[] { "CourseId", "SemesterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CoursePrerequisites_CourseId_IsActive",
                table: "CoursePrerequisites",
                columns: new[] { "CourseId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_CoursePrerequisites_EffectiveFromSemesterId",
                table: "CoursePrerequisites",
                column: "EffectiveFromSemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_CoursePrerequisites_EffectiveToSemesterId",
                table: "CoursePrerequisites",
                column: "EffectiveToSemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_CoursePrerequisites_PrerequisiteCourseId",
                table: "CoursePrerequisites",
                column: "PrerequisiteCourseId");

            migrationBuilder.CreateIndex(
                name: "UQ_CoursePrerequisites_CourseId_PrerequisiteCourseId_EffectiveFromSemesterId",
                table: "CoursePrerequisites",
                columns: new[] { "CourseId", "PrerequisiteCourseId", "EffectiveFromSemesterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseRecommendationItems_CourseId",
                table: "CourseRecommendationItems",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseRecommendationItems_SetId_Priority",
                table: "CourseRecommendationItems",
                columns: new[] { "SetId", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseRecommendationSets_CreatedByUserId",
                table: "CourseRecommendationSets",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseRecommendationSets_SemesterId",
                table: "CourseRecommendationSets",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseRecommendationSets_StudentId_SemesterId_Status",
                table: "CourseRecommendationSets",
                columns: new[] { "StudentId", "SemesterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CoordinatorAdvisorId",
                table: "Courses",
                column: "CoordinatorAdvisorId");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_DepartmentId",
                table: "Courses",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "UQ_Courses_CourseCode",
                table: "Courses",
                column: "CourseCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Departments_Code",
                table: "Departments",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Divisions_Code",
                table: "Divisions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CourseId_SemesterId",
                table: "Enrollments",
                columns: new[] { "CourseId", "SemesterId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_GradeLetter",
                table: "Enrollments",
                column: "GradeLetter");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_OfferingId_CourseId_SemesterId",
                table: "Enrollments",
                columns: new[] { "OfferingId", "CourseId", "SemesterId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_OfferingId_Status",
                table: "Enrollments",
                columns: new[] { "OfferingId", "Status" })
                .Annotation("SqlServer:Include", new[] { "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_OverrideId",
                table: "Enrollments",
                column: "OverrideId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_RegisteredByUserId",
                table: "Enrollments",
                column: "RegisteredByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_SemesterId",
                table: "Enrollments",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_StudentId_Status",
                table: "Enrollments",
                columns: new[] { "StudentId", "Status" })
                .Annotation("SqlServer:Include", new[] { "CourseId", "SemesterId", "GradeLetter", "CreditHoursAtEnrollment" });

            migrationBuilder.CreateIndex(
                name: "UQ_Enrollments_RegistrationRequestItemId",
                table: "Enrollments",
                column: "RegistrationRequestItemId",
                unique: true,
                filter: "[RegistrationRequestItemId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_Enrollments_StudentId_CourseId_SemesterId",
                table: "Enrollments",
                columns: new[] { "StudentId", "CourseId", "SemesterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GradePublications_ProgramId",
                table: "GradePublications",
                column: "ProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_GradePublications_PublishedByUserId",
                table: "GradePublications",
                column: "PublishedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_GradePublications_SemesterId_ProgramId_ResultType",
                table: "GradePublications",
                columns: new[] { "SemesterId", "ProgramId", "ResultType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GraduationRequirements_CategoryId",
                table: "GraduationRequirements",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ImprovementPlanItems_CourseId",
                table: "ImprovementPlanItems",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ImprovementPlanItems_ImprovementPlanId",
                table: "ImprovementPlanItems",
                column: "ImprovementPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_ImprovementPlanItems_TargetSemesterId",
                table: "ImprovementPlanItems",
                column: "TargetSemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_ImprovementPlans_AdvisorId_Status",
                table: "ImprovementPlans",
                columns: new[] { "AdvisorId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ImprovementPlans_RiskId",
                table: "ImprovementPlans",
                column: "RiskId");

            migrationBuilder.CreateIndex(
                name: "IX_ImprovementPlans_StudentId_Status",
                table: "ImprovementPlans",
                columns: new[] { "StudentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ImprovementPlans_WarningId",
                table: "ImprovementPlans",
                column: "WarningId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_Channel_DeliveryStatus_LastAttemptAt",
                table: "Notifications",
                columns: new[] { "Channel", "DeliveryStatus", "LastAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RiskId",
                table: "Notifications",
                column: "RiskId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_Channel_IsRead_CreatedAt",
                table: "Notifications",
                columns: new[] { "UserId", "Channel", "IsRead", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UQ_Notifications_UserId_Channel_DedupKey",
                table: "Notifications",
                columns: new[] { "UserId", "Channel", "DedupKey" },
                unique: true,
                filter: "[DedupKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PlanElectiveGroups_StudyPlanId",
                table: "PlanElectiveGroups",
                column: "StudyPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramDivisions_ProgramId",
                table: "ProgramDivisions",
                column: "ProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_Programs_DepartmentId",
                table: "Programs",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "UQ_Programs_Code",
                table: "Programs",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId",
                table: "RefreshTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationPeriods_OpenedByUserId",
                table: "RegistrationPeriods",
                column: "OpenedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationPeriods_SemesterId_PeriodType_State",
                table: "RegistrationPeriods",
                columns: new[] { "SemesterId", "PeriodType", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationRequestItems_CourseId",
                table: "RegistrationRequestItems",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationRequestItems_RequestId",
                table: "RegistrationRequestItems",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationRequestItems_SourceRecItemId",
                table: "RegistrationRequestItems",
                column: "SourceRecItemId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationRequests_ActingUserId",
                table: "RegistrationRequests",
                column: "ActingUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationRequests_PeriodId",
                table: "RegistrationRequests",
                column: "PeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationRequests_SemesterId_Status",
                table: "RegistrationRequests",
                columns: new[] { "SemesterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationRequests_StudentId",
                table: "RegistrationRequests",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UQ_RegistrationRequests_StudentId_SemesterId",
                table: "RegistrationRequests",
                columns: new[] { "StudentId", "SemesterId" },
                unique: true,
                filter: "[Status] = N'Draft'");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationValidationResults_ItemId",
                table: "RegistrationValidationResults",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationValidationResults_RequestId",
                table: "RegistrationValidationResults",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "UQ_RequirementCategories_Code",
                table: "RequirementCategories",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RiskDetectionRuns_SemesterId",
                table: "RiskDetectionRuns",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "UQ_Roles_RoleName",
                table: "Roles",
                column: "RoleName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RuleOverrides_GrantedByUserId",
                table: "RuleOverrides",
                column: "GrantedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleOverrides_SemesterId",
                table: "RuleOverrides",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleOverrides_StudentId",
                table: "RuleOverrides",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentProgramChoices_ProgramId",
                table: "StudentProgramChoices",
                column: "ProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentProgramChoices_RoundSemesterId_ProgramId_Outcome",
                table: "StudentProgramChoices",
                columns: new[] { "RoundSemesterId", "ProgramId", "Outcome" });

            migrationBuilder.CreateIndex(
                name: "UQ_StudentProgramChoices_StudentId_PreferenceOrder_RoundSemesterId",
                table: "StudentProgramChoices",
                columns: new[] { "StudentId", "PreferenceOrder", "RoundSemesterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_StudentProgramChoices_StudentId_ProgramId_RoundSemesterId",
                table: "StudentProgramChoices",
                columns: new[] { "StudentId", "ProgramId", "RoundSemesterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Students_AdmissionSemesterId",
                table: "Students",
                column: "AdmissionSemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_Students_DivisionId",
                table: "Students",
                column: "DivisionId");

            migrationBuilder.CreateIndex(
                name: "IX_Students_ProgramId",
                table: "Students",
                column: "ProgramId");

            migrationBuilder.CreateIndex(
                name: "UQ_Students_NationalId",
                table: "Students",
                column: "NationalId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Students_StudentNumber",
                table: "Students",
                column: "StudentNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Students_UserId",
                table: "Students",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentSemesterSummaries_SemesterId_StandingCode",
                table: "StudentSemesterSummaries",
                columns: new[] { "SemesterId", "StandingCode" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentSemesterSummaries_StandingCode",
                table: "StudentSemesterSummaries",
                column: "StandingCode");

            migrationBuilder.CreateIndex(
                name: "UQ_StudentSemesterSummaries_StudentId_SemesterId",
                table: "StudentSemesterSummaries",
                columns: new[] { "StudentId", "SemesterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentStudyPlans_StudentId_EffectiveFrom",
                table: "StudentStudyPlans",
                columns: new[] { "StudentId", "EffectiveFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentStudyPlans_StudyPlanId",
                table: "StudentStudyPlans",
                column: "StudyPlanId");

            migrationBuilder.CreateIndex(
                name: "UQ_StudentStudyPlans_StudentId",
                table: "StudentStudyPlans",
                column: "StudentId",
                unique: true,
                filter: "[EffectiveTo] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlanCourses_CategoryId",
                table: "StudyPlanCourses",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlanCourses_CourseId",
                table: "StudyPlanCourses",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlanCourses_ElectiveGroupId",
                table: "StudyPlanCourses",
                column: "ElectiveGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlans_DivisionId_Status",
                table: "StudyPlans",
                columns: new[] { "DivisionId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlans_EffectiveFromSemesterId",
                table: "StudyPlans",
                column: "EffectiveFromSemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlans_EffectiveToSemesterId",
                table: "StudyPlans",
                column: "EffectiveToSemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlans_ProgramId_Status_VersionNo",
                table: "StudyPlans",
                columns: new[] { "ProgramId", "Status", "VersionNo" });

            migrationBuilder.CreateIndex(
                name: "UQ_StudyPlans_DivisionId_VersionNo",
                table: "StudyPlans",
                columns: new[] { "DivisionId", "VersionNo" },
                unique: true,
                filter: "[DivisionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_StudyPlans_ProgramId_VersionNo",
                table: "StudyPlans",
                columns: new[] { "ProgramId", "VersionNo" },
                unique: true,
                filter: "[ProgramId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_RoleId",
                table: "UserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UQ_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AcademicRules");

            migrationBuilder.DropTable(
                name: "AdvisingNotes");

            migrationBuilder.DropTable(
                name: "AdvisorAssignments");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "CoursePrerequisites");

            migrationBuilder.DropTable(
                name: "Enrollments");

            migrationBuilder.DropTable(
                name: "GradePublications");

            migrationBuilder.DropTable(
                name: "GraduationRequirements");

            migrationBuilder.DropTable(
                name: "ImprovementPlanItems");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "ProgramDivisions");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "RegistrationValidationResults");

            migrationBuilder.DropTable(
                name: "StudentProgramChoices");

            migrationBuilder.DropTable(
                name: "StudentSemesterSummaries");

            migrationBuilder.DropTable(
                name: "StudentStudyPlans");

            migrationBuilder.DropTable(
                name: "StudyPlanCourses");

            migrationBuilder.DropTable(
                name: "UserRoles");

            migrationBuilder.DropTable(
                name: "AdvisingMeetings");

            migrationBuilder.DropTable(
                name: "CourseOfferings");

            migrationBuilder.DropTable(
                name: "GradeScales");

            migrationBuilder.DropTable(
                name: "RuleOverrides");

            migrationBuilder.DropTable(
                name: "ImprovementPlans");

            migrationBuilder.DropTable(
                name: "RegistrationRequestItems");

            migrationBuilder.DropTable(
                name: "AcademicStandings");

            migrationBuilder.DropTable(
                name: "PlanElectiveGroups");

            migrationBuilder.DropTable(
                name: "RequirementCategories");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "AcademicWarnings");

            migrationBuilder.DropTable(
                name: "CourseRecommendationItems");

            migrationBuilder.DropTable(
                name: "RegistrationRequests");

            migrationBuilder.DropTable(
                name: "StudyPlans");

            migrationBuilder.DropTable(
                name: "AcademicRisks");

            migrationBuilder.DropTable(
                name: "CourseRecommendationSets");

            migrationBuilder.DropTable(
                name: "Courses");

            migrationBuilder.DropTable(
                name: "RegistrationPeriods");

            migrationBuilder.DropTable(
                name: "RiskDetectionRuns");

            migrationBuilder.DropTable(
                name: "Students");

            migrationBuilder.DropTable(
                name: "Advisors");

            migrationBuilder.DropTable(
                name: "Divisions");

            migrationBuilder.DropTable(
                name: "Programs");

            migrationBuilder.DropTable(
                name: "Semesters");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Departments");
        }
    }
}
