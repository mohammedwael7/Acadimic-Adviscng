using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Infrastructure.DataLoading;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T08.5")]
public sealed class ImportPeriodTests(SqlServerFixture fixture) : ImportTest(fixture)
{
    private async Task<ImportReport> LoadPeriodsAsync(string rows)
    {
        Write("semesters.csv", """
            AcademicYear,Term,StartDate,EndDate,Status
            2040/2041,First,2040-09-22,2041-01-17,Planned

            """);
        return await LoadAsync(Write("registration-periods.csv", "Semester,Type,OpensAt,ClosesAt,State\n" + rows));
    }

    [Fact]
    public async Task An_ordinary_registration_without_dates_runs_until_a_month_after_the_first_day()
    {
        AssertSaved(await LoadPeriodsAsync("2040/2041 First,Regular,,,Open\n"));

        var period = await ReadAsync(db => db.RegistrationPeriods
            .SingleAsync(p => p.Semester.AcademicYear == "2040/2041", Token));

        Assert.Equal(PeriodState.Open, period.State);
        Assert.Equal(new DateTime(2040, 9, 15), period.ScheduledOpenAt);
        Assert.Equal(new DateTime(2040, 10, 22), period.ScheduledCloseAt);
    }

    [Fact]
    public async Task Half_a_window_and_another_period_without_dates_are_refused() => AssertRefused(
        await LoadPeriodsAsync("""
            2040/2041 First,Regular,2040-09-15T08:00+03:00,,Open
            2040/2041 First,Late,,soon,Open

            """),
        "registration-periods.csv, line 2: ClosesAt is empty.",
        "registration-periods.csv, line 3: OpensAt is empty.",
        "registration-periods.csv, line 3: ClosesAt must be a time with its offset, such as 2026-09-20T08:00+03:00.");
}
