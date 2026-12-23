using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AcademicAdvising.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFinalExamMarks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AcademicRules",
                columns: new[] { "RuleId", "CreatedAt", "Description", "EffectiveFromSemesterId", "IsActive", "IsOfficial", "ProgramId", "RuleCode", "RuleValue", "SourceRef", "UpdatedAt", "ValueType" },
                values: new object[,]
                {
                    { 33, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "FINAL_THEORY_MAX", "70", "Art.19", null, "int" },
                    { 34, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "FINAL_THEORY_MAX_WITH_PRACTICAL", "60", "Art.19", null, "int" },
                    { 35, new DateTime(2026, 12, 22, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, null, "FINAL_PRACTICAL_MAX", "20", "Art.19", null, "int" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AcademicRules",
                keyColumn: "RuleId",
                keyValue: 33);

            migrationBuilder.DeleteData(
                table: "AcademicRules",
                keyColumn: "RuleId",
                keyValue: 34);

            migrationBuilder.DeleteData(
                table: "AcademicRules",
                keyColumn: "RuleId",
                keyValue: 35);
        }
    }
}
