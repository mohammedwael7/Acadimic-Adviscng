using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>Compares the migrated database with phase1-schema.tsv, which comes from the data dictionary.</summary>
[Trait("Task", "T03.12")]
public sealed class SchemaTests(SqlServerFixture fixture) : DatabaseTest(fixture)
{
    private static readonly string[] TechnicalTables =
        ["PasswordResetCodes", "RefreshTokens", "__EFMigrationsHistory"];

    private sealed record Column(
        string Table, string Name, string Type, bool Nullable, bool PrimaryKey, bool Unique, string? ForeignKey,
        string? Default);

    private sealed record ForeignKeyColumn(string TableName, string ColumnName, string Target);

    [Fact]
    public async Task Database_has_exactly_the_44_documented_tables_and_the_technical_ones()
    {
        var actual = await Db.Database.SqlQuery<string>($"SELECT name AS Value FROM sys.tables").ToListAsync(Token);
        var documented = Documented().Select(c => c.Table).Distinct().ToList();

        Assert.Equal(44, documented.Count);
        Assert.Equal(documented.Concat(TechnicalTables).Order(), actual.Order());
    }

    [Fact]
    public async Task Every_column_has_the_documented_type_nullability_and_default()
    {
        var expected = Documented().Select(c => $"{c.Table}.{c.Name} {c.Type} null={c.Nullable} default={c.Default}");

        Assert.Equal(expected.Order(), (await ActualColumnsAsync()).Order());
    }

    [Fact]
    public async Task Primary_keys_match_the_dictionary()
    {
        var actual = await Db.Database.SqlQuery<string>($"""
            SELECT CONCAT(t.name, '.', c.name) AS Value
            FROM sys.indexes i
            JOIN sys.tables t ON t.object_id = i.object_id
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.is_primary_key = 1 AND t.name NOT IN ('PasswordResetCodes', 'RefreshTokens', '__EFMigrationsHistory')
            """).ToListAsync(Token);

        Assert.Equal(Documented().Where(c => c.PrimaryKey).Select(c => $"{c.Table}.{c.Name}").Order(), actual.Order());
    }

    [Fact]
    public async Task Foreign_keys_match_the_dictionary_and_there_are_no_others()
    {
        var actual = await Db.Database.SqlQuery<ForeignKeyColumn>($"""
            SELECT t.name AS TableName, c.name AS ColumnName, r.name AS Target
            FROM sys.foreign_key_columns fc
            JOIN sys.tables t ON t.object_id = fc.parent_object_id
            JOIN sys.columns c ON c.object_id = fc.parent_object_id AND c.column_id = fc.parent_column_id
            JOIN sys.tables r ON r.object_id = fc.referenced_object_id
            WHERE t.name NOT IN ('PasswordResetCodes', 'RefreshTokens')
            """).ToListAsync(Token);
        var expected = Documented().Where(c => c.ForeignKey is not null)
            .Select(c => new ForeignKeyColumn(c.Table, c.Name, c.ForeignKey!))
            // Section 5.4 of the ERD document: this key also carries the course and the semester.
            .Append(new("Enrollments", "CourseId", "CourseOfferings"))
            .Append(new("Enrollments", "SemesterId", "CourseOfferings"));

        Assert.Equal(expected.Select(f => f.ToString()).Order(), actual.Select(f => f.ToString()).Order());
    }

    [Fact]
    public async Task Documented_unique_columns_have_a_unique_index()
    {
        var actual = await Db.Database.SqlQuery<string>($"""
            SELECT CONCAT(t.name, '.', MAX(c.name)) AS Value
            FROM sys.indexes i
            JOIN sys.tables t ON t.object_id = i.object_id
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.is_unique = 1 AND i.is_primary_key = 0
            GROUP BY t.name, i.name
            HAVING COUNT(*) = 1
            """).ToListAsync(Token);

        Assert.Empty(Documented().Where(c => c.Unique).Select(c => $"{c.Table}.{c.Name}").Except(actual));
    }

    [Fact]
    public async Task Only_draft_items_and_results_cascade()
    {
        var actual = await Db.Database.SqlQuery<string>($"""
            SELECT t.name AS Value FROM sys.foreign_keys f JOIN sys.tables t ON t.object_id = f.parent_object_id
            WHERE f.delete_referential_action <> 0
            """).ToListAsync(Token);

        Assert.Equal(["RegistrationRequestItems", "RegistrationValidationResults"], actual.Order());
    }

    [Fact]
    public async Task Every_foreign_key_column_leads_an_index()
    {
        var unindexed = await Db.Database.SqlQuery<string>($"""
            SELECT CONCAT(OBJECT_NAME(fc.parent_object_id), '.', COL_NAME(fc.parent_object_id, fc.parent_column_id)) AS Value
            FROM sys.foreign_key_columns fc
            WHERE fc.constraint_column_id = 1 AND NOT EXISTS (
                SELECT 1 FROM sys.index_columns ic
                WHERE ic.object_id = fc.parent_object_id AND ic.column_id = fc.parent_column_id AND ic.key_ordinal = 1
                  AND NOT EXISTS (SELECT 1 FROM sys.indexes i WHERE i.object_id = ic.object_id
                                  AND i.index_id = ic.index_id AND i.has_filter = 1
                                  AND i.filter_definition NOT LIKE '%IS NOT NULL%'))
            """).ToListAsync(Token);

        // An index filtered to the current row does not count, because it cannot serve a student's history.
        Assert.Empty(unindexed);
    }

    [Fact]
    public void Every_enum_value_fits_its_column()
    {
        var tooLong =
            from property in Db.GetService<IDesignTimeModel>().Model
                .GetEntityTypes().SelectMany(e => e.GetProperties())
            let type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType
            where type.IsEnum
            from object value in Enum.GetValues(type)
            let code = (string)property.GetValueConverter()!.ConvertToProvider(value)!
            where code.Length > property.GetMaxLength()
            select $"{property.DeclaringType.DisplayName()}.{property.Name}: {code}";

        Assert.Empty(tooLong);
    }

    [Fact]
    public void Migrations_are_up_to_date_with_the_model() => Assert.False(Db.Database.HasPendingModelChanges());

    private static List<Column> Documented() =>
        File.ReadLines(Path.Combine(AppContext.BaseDirectory, "phase1-schema.tsv"))
            .Where(line => line.Length > 0 && line[0] != '#')
            .Select(line => line.Split('\t'))
            .Select(f => new Column(
                f[0], f[1], f[2], f[3] == "NULL", f[4].Contains("PK"), f[4].Contains("UQ"),
                f[4].Contains("FK→") ? f[4][(f[4].IndexOf('→') + 1)..].Split(',')[0] : null,
                f[5].Length == 0 ? null : f[5]))
            .ToList();

    private async Task<List<string>> ActualColumnsAsync()
    {
        // SQL Server wraps defaults, such as (N'Draft') or (CONVERT([bit],(1))). The query unwraps them.
        var rows = await Db.Database.SqlQuery<ActualColumn>($"""
            SELECT t.name AS TableName, c.name AS ColumnName, ty.name AS TypeName, c.max_length AS MaxLength,
                   c.precision AS Precision, c.scale AS Scale, c.is_nullable AS IsNullable, d.definition AS DefaultSql
            FROM sys.columns c
            JOIN sys.tables t ON t.object_id = c.object_id
            JOIN sys.types ty ON ty.user_type_id = c.user_type_id
            LEFT JOIN sys.default_constraints d ON d.object_id = c.default_object_id
            WHERE t.name NOT IN ('PasswordResetCodes', 'RefreshTokens', '__EFMigrationsHistory') AND c.name <> 'RowVersion'
            """).ToListAsync(Token);
        return rows.ConvertAll(r => $"{r.TableName}.{r.ColumnName} {r.FullType} null={r.IsNullable} default={r.Default}");
    }

    private sealed record ActualColumn(
        string TableName, string ColumnName, string TypeName, short MaxLength, byte Precision, byte Scale,
        bool IsNullable, string? DefaultSql)
    {
        public string FullType => TypeName switch
        {
            "nvarchar" => $"nvarchar({(MaxLength == -1 ? "max" : MaxLength / 2)})",
            "decimal" => $"decimal({Precision},{Scale})",
            _ => TypeName,
        };

        public string? Default
        {
            get
            {
                if (DefaultSql is null)
                {
                    return null;
                }

                var text = System.Text.RegularExpressions.Regex.Match(DefaultSql, "N?('.*')");
                var number = System.Text.RegularExpressions.Regex.Match(DefaultSql, @"\((\d+)\)");
                return DefaultSql.Contains("sysutcdatetime", StringComparison.OrdinalIgnoreCase) ? "SYSUTCDATETIME()"
                    : text.Success ? text.Groups[1].Value
                    : number.Success ? number.Groups[1].Value
                    : DefaultSql;
            }
        }
    }
}

[Trait("Task", "T03.12")]
public sealed class MigrationTests(SqlServerFixture fixture)
{
    [Fact]
    [Trait("Task", "T04.7")]
    public async Task Plans_that_already_exist_get_the_hours_of_their_courses()
    {
        var token = TestContext.Current.CancellationToken;
        await using AppDbContext context = fixture.CreateContextForEmptyDatabase();
        await context.Database.MigrateAsync("AddFinalExamMarks", token);
        await context.Database.ExecuteSqlAsync($"""
            INSERT Semesters (AcademicYear, Term, StartDate, EndDate) VALUES ('2025/2026', 'First', '2025-09-20', '2026-01-10');
            INSERT Courses (CourseCode, TitleAr, CreditHours, CourseLevel, DepartmentId) VALUES ('A', 'A', 2, 2, 1), ('B', 'B', 3, 2, 1);
            INSERT StudyPlans (ProgramId, PlanName, EffectiveFromSemesterId) SELECT 1, 'P', SemesterId FROM Semesters;
            INSERT StudyPlanCourses (StudyPlanId, CourseId, CategoryId) SELECT StudyPlanId, CourseId, 1 FROM StudyPlans, Courses;
            """, token);

        await context.Database.MigrateAsync(token);

        Assert.Equal(["A 2", "B 3"], await context.StudyPlanCourses.OrderBy(c => c.Course.CourseCode)
            .Select(c => c.Course.CourseCode + " " + c.CreditHours).ToListAsync(token));
    }

    [Fact]
    public async Task Migration_applies_to_an_empty_database_and_can_be_reversed()
    {
        var token = TestContext.Current.CancellationToken;
        await using AppDbContext context = fixture.CreateContextForEmptyDatabase();

        await context.Database.MigrateAsync(token);
        Assert.Equal(28, await context.Programs.CountAsync(token));

        await context.Database.MigrateAsync(Migration.InitialDatabase, token);
        var left = await context.Database.SqlQuery<string>($"SELECT name AS Value FROM sys.tables").ToListAsync(token);
        Assert.Equal(["__EFMigrationsHistory"], left);
    }
}
