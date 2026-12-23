using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcademicAdvising.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StorePlanSpecificCourses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Courses_CourseCode",
                table: "Courses");

            migrationBuilder.AddColumn<byte>(
                name: "CreditHours",
                table: "StudyPlanCourses",
                type: "tinyint",
                nullable: true);

            // Until now a plan counted the hours of the catalog. EXEC lets a generated script use the new column.
            migrationBuilder.Sql("""
                EXEC(N'UPDATE pc SET CreditHours = c.CreditHours
                       FROM StudyPlanCourses pc JOIN Courses c ON c.CourseId = pc.CourseId');
                """);

            migrationBuilder.AlterColumn<byte>(
                name: "CreditHours",
                table: "StudyPlanCourses",
                type: "tinyint",
                nullable: false,
                oldClrType: typeof(byte),
                oldType: "tinyint",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UnknownPrerequisites",
                table: "StudyPlanCourses",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeVariant",
                table: "Courses",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StudyPlanCoursePrerequisites",
                columns: table => new
                {
                    StudyPlanId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    GroupNo = table.Column<byte>(type: "tinyint", nullable: false),
                    PrerequisiteCourseId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyPlanCoursePrerequisites", x => new { x.StudyPlanId, x.CourseId, x.GroupNo, x.PrerequisiteCourseId });
                    table.CheckConstraint("CK_StudyPlanCoursePrerequisites_NotSelf", "[CourseId] <> [PrerequisiteCourseId]");
                    table.ForeignKey(
                        name: "FK_StudyPlanCoursePrerequisites_Courses_PrerequisiteCourseId",
                        column: x => x.PrerequisiteCourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                    table.ForeignKey(
                        name: "FK_StudyPlanCoursePrerequisites_StudyPlanCourses_StudyPlanId_CourseId",
                        columns: x => new { x.StudyPlanId, x.CourseId },
                        principalTable: "StudyPlanCourses",
                        principalColumns: new[] { "StudyPlanId", "CourseId" });
                });

            migrationBuilder.CreateIndex(
                name: "UQ_Courses_CourseCode_CodeVariant",
                table: "Courses",
                columns: new[] { "CourseCode", "CodeVariant" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlanCoursePrerequisites_PrerequisiteCourseId",
                table: "StudyPlanCoursePrerequisites",
                column: "PrerequisiteCourseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudyPlanCoursePrerequisites");

            migrationBuilder.DropIndex(
                name: "UQ_Courses_CourseCode_CodeVariant",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "CreditHours",
                table: "StudyPlanCourses");

            migrationBuilder.DropColumn(
                name: "UnknownPrerequisites",
                table: "StudyPlanCourses");

            migrationBuilder.DropColumn(
                name: "CodeVariant",
                table: "Courses");

            migrationBuilder.CreateIndex(
                name: "UQ_Courses_CourseCode",
                table: "Courses",
                column: "CourseCode",
                unique: true);
        }
    }
}
