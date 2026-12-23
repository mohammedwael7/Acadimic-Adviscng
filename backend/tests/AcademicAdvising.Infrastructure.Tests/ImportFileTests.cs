using System.Text;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T04.1")]
public sealed class ImportFileTests(SqlServerFixture fixture) : ImportTest(fixture)
{
    private const string Header = "AcademicYear,Term,StartDate,EndDate,Status\n";

    [Fact]
    public async Task Every_bad_value_is_reported_with_its_line()
    {
        var folder = Write("semesters.csv", Header
            + "2025/2026,First,2025-09-20,2026-01-15,Closed\n"
            + "2025/2026,Third,20/9/2025,,1\n"
            + "\n");

        AssertRefused(await LoadAsync(folder),
            "semesters.csv, line 3: Term must be one of: First, Second, Summer.",
            "semesters.csv, line 3: StartDate must be a date such as 2026-09-20.",
            "semesters.csv, line 3: EndDate is empty.",
            "semesters.csv, line 3: EndDate must be a date such as 2026-09-20.",
            "semesters.csv, line 3: Status must be one of: Planned, InProgress, Closed.");
    }

    [Fact]
    public async Task A_line_with_missing_values_is_refused()
    {
        var folder = Write("semesters.csv", Header + "2025/2026,Second\n");

        AssertRefused(await LoadAsync(folder), "semesters.csv, line 2: The line has 2 values instead of 5.");
    }

    [Fact]
    public async Task Wrong_columns_are_named()
    {
        var folder = Write("semesters.csv", "AcademicYear,Term,StartDate,Finish,Status\n");

        AssertRefused(await LoadAsync(folder),
            "semesters.csv: Column EndDate is missing.", "semesters.csv: Column 'Finish' is unknown.");
    }

    [Fact]
    public async Task An_unknown_file_name_is_not_skipped_in_silence()
    {
        var report = await LoadAsync(Write("semster.csv", Header));

        Assert.StartsWith("semster.csv: Unknown file.", Assert.Single(report.Errors).ToString());
    }

    [Fact]
    public async Task A_folder_that_is_missing_or_empty_is_refused()
    {
        AssertRefused(await LoadAsync("/nowhere"), "/nowhere: The folder does not exist.");
        Assert.EndsWith("There are no CSV files.", Assert.Single((await LoadAsync(Write("a.txt", ""))).Errors).ToString());
    }

    [Fact]
    public async Task A_file_that_is_not_utf8_is_refused_instead_of_saving_broken_arabic()
    {
        var folder = Write("courses.csv", "CourseCode,TitleAr\nر 101,تفاضل\n", Encoding.Latin1);
        await File.WriteAllBytesAsync(Path.Combine(folder, "courses.csv"), [0x43, 0xC7, 0xE1, 0x0A], Token);

        AssertRefused(await LoadAsync(folder), "courses.csv: The file is not UTF-8. In Excel, save it as 'CSV UTF-8'.");
    }

    [Fact]
    public async Task The_semicolon_of_some_excel_settings_is_understood()
    {
        var folder = Write("semesters.csv",
            "AcademicYear;Term;StartDate;EndDate;Status\n2025/2026;First;2025-09-20;2026-01-15;Planned\n");

        AssertSaved(await LoadAsync(folder));
        Assert.Equal(1, await ReadAsync(db => db.Semesters.CountAsync(Token)));
    }

    [Fact]
    public async Task One_error_saves_nothing_at_all()
    {
        Write("semesters.csv", Header + "2025/2026,First,2025-09-20,2026-01-15,Planned\n");
        var folder = Write("prerequisites.csv", "CourseCode,RequiresCode,EffectiveFrom\nس 1,س 2,2025/2026 First\n");

        AssertRefused(await LoadAsync(folder),
            "prerequisites.csv, line 2: Unknown course 'س 1'.", "prerequisites.csv, line 2: Unknown course 'س 2'.");
        Assert.Equal(0, await ReadAsync(db => db.Semesters.CountAsync(Token)));
    }

    [Fact]
    public async Task A_check_shows_the_report_and_saves_nothing()
    {
        var folder = Write("semesters.csv", Header + "2025/2026,First,2025-09-20,2026-01-15,Planned\n");

        var report = await ImportAsync(new([folder], CheckOnly: true));

        Assert.Equal((false, 1, 0), (report.Saved, report.Files.Single().Added, report.Errors.Count));
        Assert.Equal(0, await ReadAsync(db => db.Semesters.CountAsync(Token)));
    }

    [Fact]
    public async Task A_repeated_row_is_refused()
    {
        const string row = "2025/2026,First,2025-09-20,2026-01-15,Planned\n";

        AssertRefused(await LoadAsync(Write("semesters.csv", Header + row + row)),
            "semesters.csv, line 3: This repeats line 2.");
    }

    [Fact]
    public async Task A_semester_is_corrected_and_only_moves_forward()
    {
        AssertSaved(await LoadAsync(Write("semesters.csv", Header + "2025/2026,First,2025-09-20,2026-01-15,InProgress\n")));

        var report = await LoadAsync(Write("semesters.csv", Header + "2025/2026,First,2025-09-20,2026-01-22,InProgress\n"));
        AssertSaved(report);
        Assert.Equal((0, 1, 0), (report.Files[0].Added, report.Files[0].Updated, report.Files[0].Unchanged));

        AssertRefused(await LoadAsync(Write("semesters.csv", Header + "2025/2026,First,2025-09-20,2026-01-22,Planned\n")),
            "semesters.csv, line 2: The semester is already InProgress and cannot go back to Planned.");
    }
}
