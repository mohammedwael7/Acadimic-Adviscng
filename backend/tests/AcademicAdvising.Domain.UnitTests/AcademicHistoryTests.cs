using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using static AcademicAdvising.Domain.UnitTests.AcademicCalculations;

namespace AcademicAdvising.Domain.UnitTests;

/// <summary>Phase gate of T06: whole journeys whose every number was worked out by hand first.</summary>
[Trait("Gate", "T06")]
public class AcademicHistoryTests
{
    private static SemesterResults Semester(int id, Term term, params CourseResult[] results) =>
        new(id, term, Rules, results);

    [Fact]
    public void A_good_student_moves_up_at_the_end_of_the_first_year()
    {
        // Term 1: 5 courses x 3 h. Points 4.0, 3.0, 2.0, 1.2, fail: (12 + 9 + 6 + 3.6 + 0) / 15 = 2.04.
        // Term 2: 5 courses x 3 h, all 3.0: 45 / 15 = 3.00. Cumulative: (30.6 + 45) / 30 = 2.52. 9 courses passed.
        var history = AcademicHistory.Calculate(Plan(),
        [
            Semester(1, Term.First, Passed(101, 4.0), Passed(102, 3.0), Passed(103, 2.0), Passed(104, 1.2), Failed(105)),
            Semester(2, Term.Second, [.. Courses(106, 5).Select(id => Passed(id, 3.0))]),
        ]);

        Assert.Equal(
        [
            new(1, new(2.04m, 2.04m, 15, 12, 15, 12, 1, StandingCode.Good), false),
            new(2, new(3.00m, 2.52m, 15, 15, 30, 27, 2, StandingCode.Good), false),
        ], history);
    }

    [Fact]
    public void A_struggling_student_goes_from_warning_to_probation_to_dismissal_risk_and_back()
    {
        // S1: 2.0 and 4 failures: 6 / 15 = 0.40.
        // S2: the same 4 fail again and 1.5: term 4.5 / 15 = 0.30. Cumulative counts each failure once:
        //     (6 + 4.5) / (15 + 3) = 0.58.
        // S3 summer: passes 102 and 103 with 1.0: term 6 / 6 = 1.00. Cumulative: 16.5 / 24 = 0.69.
        // S4: passes 107 with 1.0 and fails 104, 105 again: term 3 / 9 = 0.33. Cumulative: 19.5 / 27 = 0.72.
        // S5: passes 104, 105, 108 with 4.0: 36 / 9 = 4.00. Cumulative: 55.5 / 36 = 1.54.
        var history = AcademicHistory.Calculate(Plan(),
        [
            Semester(1, Term.First, Passed(101, 2.0), Failed(102), Failed(103), Failed(104), Failed(105)),
            Semester(2, Term.Second, Passed(106, 1.5), Failed(102), Failed(103), Failed(104), Failed(105)),
            Semester(3, Term.Summer, Passed(102, 1.0), Passed(103, 1.0)),
            Semester(4, Term.First, Passed(107, 1.0), Failed(104), Failed(105)),
            Semester(5, Term.Second, Passed(104, 4.0), Passed(105, 4.0), Passed(108, 4.0)),
        ]);

        Assert.Equal(
        [
            new(1, new(0.40m, 0.40m, 15, 3, 15, 3, 1, StandingCode.Warning), false),
            new(2, new(0.30m, 0.58m, 15, 3, 18, 6, 1, StandingCode.Probation), false),
            new(3, new(1.00m, 0.69m, 6, 6, 24, 12, 1, StandingCode.Probation), false),
            new(4, new(0.33m, 0.72m, 9, 3, 27, 15, 1, StandingCode.Probation), true),
            new(5, new(4.00m, 1.54m, 9, 9, 36, 24, 2, StandingCode.Good), false),
        ], history);
    }

    [Fact]
    public void A_semester_without_results_leaves_no_row()
    {
        var history = AcademicHistory.Calculate(Plan(),
        [
            Semester(1, Term.First, Failed(101)),
            Semester(2, Term.Second),
            Semester(3, Term.First, Failed(102)),
        ]);

        Assert.Equal([1, 3], history.Select(h => h.SemesterId));
        Assert.Equal(StandingCode.Probation, history[1].Figures.StandingCode);
    }

    [Fact]
    public void An_exemption_shows_only_in_the_cumulative_earned_hours()
    {
        var history = AcademicHistory.Calculate(Plan(), [Semester(1, Term.First, Exempted(101), Passed(102, 3.0))]);

        Assert.Equal(new SemesterFigures(3m, 3m, 3, 3, 3, 6, 1, StandingCode.Good), history.Single().Figures);
    }
}
