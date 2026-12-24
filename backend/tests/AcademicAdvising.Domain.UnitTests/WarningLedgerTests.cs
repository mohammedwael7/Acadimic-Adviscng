using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Risk;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T12.1")]
[Trait("Gate", "T12")]
public class WarningLedgerTests
{
    private const StandingCode Good = StandingCode.Good, Low = StandingCode.Warning, Probation = StandingCode.Probation;

    private readonly List<AcademicWarning> _warnings = [];

    /// <summary>The semesters are numbered from 1. All are published unless a test says otherwise.</summary>
    private WarningChanges Settle(StandingCode[] standings, params int[] hidden)
    {
        var outcomes = standings.Select((standing, i) => new SemesterOutcome(
            i + 1, new(1m, standing == Good ? 1.5m : 0.9m, 15, 6, 15, 6, 1, standing), false)).ToList();
        var changes = WarningLedger.Settle(7, outcomes, _warnings, id => !hidden.Contains(id), Now);
        _warnings.AddRange(changes.Issued);
        return changes;
    }

    private IEnumerable<(int Semester, byte Number, WarningStatus Status, int? Resolved)> Rows() =>
        _warnings.Select(w => (w.SemesterId, w.WarningNumber, w.Status, w.ResolvedSemesterId));

    [Fact]
    public void A_good_student_gets_no_warning()
    {
        Settle([Good, Good]);

        Assert.Empty(_warnings);
    }

    [Fact]
    public void The_first_low_cgpa_gives_a_first_warning_by_the_system()
    {
        Settle([Good, Low]);

        var warning = Assert.Single(_warnings);
        Assert.Equal((7, 2, (byte)1, WarningReason.LowCgpa, 0.9m, WarningStatus.Active, null),
            (warning.StudentId, warning.SemesterId, warning.WarningNumber, warning.ReasonCode, warning.CgpaAtIssue!.Value,
                warning.Status, warning.IssuedByUserId));
    }

    [Fact]
    public void A_repeated_low_cgpa_gives_the_second_warning_and_there_is_no_third()
    {
        Settle([Low, Probation, Probation]);

        Assert.Equal([(1, 1, WarningStatus.Active, null), (2, 2, WarningStatus.Active, null)], Rows());
    }

    [Fact]
    public void A_summer_that_keeps_the_standing_gives_no_new_warning()
    {
        Settle([Low, Low]);

        Assert.Single(_warnings);
    }

    [Fact]
    public void A_recovered_cgpa_ends_the_warnings_and_a_later_fall_starts_again_with_the_first()
    {
        var changes = Settle([Low, Probation, Good, Low]);

        Assert.Equal(
            [(1, 1, WarningStatus.Resolved, 3), (2, 2, WarningStatus.Resolved, 3), (4, 1, WarningStatus.Active, null)],
            Rows());
        Assert.Equal((3, 2, 0), (changes.Issued.Count, changes.Resolved, changes.Cancelled));
    }

    [Fact]
    public void An_ended_warning_would_reveal_a_hidden_cgpa_so_it_waits_for_the_publication()
    {
        Settle([Low, Good], hidden: 2);
        Assert.Equal(WarningStatus.Active, Assert.Single(_warnings).Status);

        Assert.Equal(1, Settle([Low, Good]).Resolved);
        Assert.Equal([(1, 1, WarningStatus.Resolved, 2)], Rows());

        // The publication was withdrawn.
        Settle([Low, Good], hidden: 2);
        Assert.Equal([(1, 1, WarningStatus.Active, null)], Rows());
    }

    [Fact]
    public void Running_again_changes_nothing()
    {
        Settle([Low, Good, Low, Probation]);
        var before = Rows().ToList();

        var again = Settle([Low, Good, Low, Probation]);

        Assert.Equal((0, 0, 0), (again.Issued.Count, again.Resolved, again.Cancelled));
        Assert.Equal(before, Rows());
    }

    [Fact]
    public void A_corrected_grade_cancels_the_warning_that_it_disproves()
    {
        Settle([Low, Good]);

        Assert.Equal(1, Settle([Good, Good]).Cancelled);

        var warning = Assert.Single(_warnings);
        Assert.Equal((WarningStatus.Cancelled, null), (warning.Status, warning.ResolvedSemesterId));
        Assert.NotNull(warning.ResolutionNote);
        Assert.Equal(0, Settle([Good, Good]).Cancelled);
    }

    [Fact]
    public void A_warning_that_a_person_issued_or_that_has_another_reason_is_left_alone()
    {
        _warnings.Add(new(7, 1, 1, WarningReason.LowCgpa, 0.9m, Now, issuedByUserId: 5));
        _warnings.Add(new(7, 1, 1, WarningReason.Other, null, Now));

        Settle([Good, Good]);

        Assert.All(_warnings, w => Assert.Equal(WarningStatus.Active, w.Status));
    }
}
