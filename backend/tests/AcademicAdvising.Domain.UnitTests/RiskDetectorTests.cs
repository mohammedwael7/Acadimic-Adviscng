using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Risk;
using static AcademicAdvising.Domain.AcademicPolicy.StandingCode;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T10.1")]
public class RiskDetectorTests
{
    private static readonly RuleSet Rules = AcademicCalculations.RulesWith(
        new(AcademicRuleCodes.RiskCgpaDropMargin, RuleValueType.Decimal, "0.30", false, "ASSUMPTION"),
        AcademicCalculations.Int(AcademicRuleCodes.RiskRepeatFailCount, 2));

    private static CourseName Course(int id) => new(id, $"س {id}", $"مقرر {id}");

    /// <summary>A course of this term that needs one course of every group.</summary>
    private static PlannedCourse Needing(int course, params int[][] groups) =>
        new(Course(course), [.. groups.Select(oneOf => oneOf.Select(Course).ToList())]);

    private static CourseAttempt[] Attempts(int course, params AttemptOutcome[] outcomes) =>
        [.. outcomes.Select(o => new CourseAttempt(Course(course), o))];

    private static SemesterFact Semester(
        double cgpa, StandingCode standing = Good, Term term = Term.First, byte level = 1, bool followsPrevious = true) =>
        new(term, (decimal)cgpa, level, standing, followsPrevious);

    private static IReadOnlyList<DetectedRisk> Detect(
        SemesterFact[]? semesters = null, CourseAttempt[]? attempts = null, byte[]? warnings = null,
        PlannedCourse[]? planned = null) =>
        RiskDetector.Detect(new(1, semesters ?? [], attempts ?? [], warnings ?? [], planned ?? []), Rules);

    private static RiskSeverity? Severity(IReadOnlyList<DetectedRisk> risks, RiskType type) =>
        risks.SingleOrDefault(r => r.Type == type)?.Finding.Severity;

    [Fact]
    public void A_new_or_a_good_student_has_no_risk()
    {
        Assert.Empty(Detect());
        Assert.Empty(Detect([Semester(3.2), Semester(3.1, term: Term.Second, level: 2)],
            Attempts(1, AttemptOutcome.Failed, AttemptOutcome.Passed),
            planned: [Needing(5, [1])]));
    }

    [Theory]
    [InlineData(Warning, RiskSeverity.Medium)]
    [InlineData(Probation, RiskSeverity.High)]
    public void A_cgpa_under_the_limit_is_worse_when_it_is_repeated(StandingCode standing, RiskSeverity severity)
    {
        var risk = Assert.Single(Detect([Semester(0.95, standing)]));

        Assert.Equal((RiskType.LowCgpa, "", severity, "CGPA", 0.95m),
            (risk.Type, risk.ScopeKey, risk.Finding.Severity, risk.Finding.MetricName, risk.Finding.MetricValue));
        Assert.Equal("المعدل التراكمي 0.95 أقل من الحد 1.00", risk.Finding.ReasonText);
    }

    [Theory]
    [InlineData(2.70, true)]
    [InlineData(2.71, false)]
    public void A_fall_of_the_margin_since_the_semester_before_is_a_risk(double cgpa, bool isRisk) =>
        Assert.Equal(isRisk ? RiskSeverity.Low : null,
            Severity(Detect([Semester(2.0), Semester(3.0), Semester(cgpa, level: 2)]), RiskType.LowCgpa));

    [Fact]
    public void The_fall_is_not_measured_across_an_unpublished_semester() =>
        Assert.Empty(Detect([Semester(3.0), Semester(2.0, followsPrevious: false, level: 2)]));

    [Theory]
    [InlineData(new byte[] { 1 }, RiskSeverity.Medium)]
    [InlineData(new byte[] { 2, 1 }, RiskSeverity.High)]
    public void An_active_warning_is_one_risk_and_the_second_warning_is_high(byte[] warnings, RiskSeverity severity)
    {
        var risk = Assert.Single(Detect(warnings: warnings));

        Assert.Equal((RiskType.WarningStatus, severity, (decimal?)warnings.Max()),
            (risk.Type, risk.Finding.Severity, risk.Finding.MetricValue));
    }

    [Theory]
    [InlineData(1, null)]
    [InlineData(2, RiskSeverity.Medium)]
    [InlineData(3, RiskSeverity.High)]
    public void Failing_the_same_course_again_is_a_risk_about_that_course(int failures, RiskSeverity? severity)
    {
        var attempts = Attempts(7, [.. Enumerable.Repeat(AttemptOutcome.Failed, failures)]);

        var risks = Detect(attempts: [.. attempts, .. Attempts(8, AttemptOutcome.Failed)]);

        Assert.Equal(severity, Severity(risks, RiskType.RepeatedFailure));
        Assert.All(risks, r => Assert.Equal("7", r.ScopeKey));
    }

    [Fact]
    public void Passing_the_course_ends_the_repeated_failure_but_retaking_it_does_not()
    {
        CourseAttempt[] failedTwice = Attempts(7, AttemptOutcome.Failed, AttemptOutcome.Failed);

        Assert.Single(Detect(attempts: [.. failedTwice, .. Attempts(7, AttemptOutcome.Pending)]));
        Assert.Empty(Detect(attempts: [.. failedTwice, .. Attempts(7, AttemptOutcome.Passed)]));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(AttemptOutcome.Failed, true)]
    [InlineData(AttemptOutcome.Pending, false)]
    [InlineData(AttemptOutcome.Passed, false)]
    public void A_planned_course_waits_for_its_prerequisite_until_that_is_registered(
        AttemptOutcome? prerequisite, bool isRisk)
    {
        var risks = Detect(attempts: prerequisite is null ? [] : Attempts(1, prerequisite.Value),
            planned: [Needing(5, [1]), Needing(6)]);

        Assert.Equal(isRisk ? ["5"] : [], risks.Select(r => r.ScopeKey));
        Assert.All(risks, r => Assert.Contains("س 1 مقرر 1", r.Finding.ReasonText));
    }

    [Fact]
    public void Only_the_prerequisites_that_are_missing_are_named()
    {
        var risk = Assert.Single(Detect(attempts: Attempts(1, AttemptOutcome.Passed),
            planned: [Needing(5, [1], [2])]));

        Assert.Equal("سجّل المتطلب الناقص أولًا: س 2 مقرر 2", risk.Finding.RecommendedNextStep);
    }

    [Theory]
    [InlineData(null, "سجّل المتطلب الناقص أولًا: س 1 مقرر 1 أو س 2 مقرر 2")]
    [InlineData(2, null)]
    public void One_of_the_alternatives_is_enough(int? passed, string? nextStep)
    {
        var risks = Detect(attempts: passed is null ? [] : Attempts(passed.Value, AttemptOutcome.Passed),
            planned: [Needing(5, [1, 2])]);

        Assert.Equal(nextStep, risks.SingleOrDefault()?.Finding.RecommendedNextStep);
    }

    [Fact]
    public void A_planned_course_that_is_already_taken_is_no_risk() => Assert.Empty(
        Detect(attempts: Attempts(5, AttemptOutcome.Pending), planned: [Needing(5, [1])]));

    [Fact]
    public void Long_course_names_still_fit_the_columns()
    {
        var many = Enumerable.Range(1, 30).Select(i => new CourseName(i, $"س {i}", new string('م', 60))).ToList();

        var finding = Assert.Single(Detect(planned: [new(Course(99), [.. many.Select(c => new[] { c })])])).Finding;

        Assert.Equal((500, 300), (finding.ReasonText.Length, finding.RecommendedNextStep!.Length));
    }

    [Theory]
    [InlineData("1", null)]
    [InlineData("1 2", null)]
    [InlineData("1 1", RiskSeverity.Medium)]
    [InlineData("1 1 1", RiskSeverity.High)]
    [InlineData("1 1 1s", RiskSeverity.Medium)]
    [InlineData("1 1 2s", null)]
    [InlineData("1 1 1 2", RiskSeverity.High)]
    [InlineData("1 2 2 3 3 4 4 4 4 4", null)]
    public void A_level_that_takes_more_than_its_two_terms_is_behind_the_plan(string levels, RiskSeverity? severity)
    {
        // Each entry is the level after one semester. An "s" marks a summer.
        var semesters = levels.Split(' ')
            .Select(l => Semester(2, term: l.EndsWith('s') ? Term.Summer : Term.First, level: (byte)(l[0] - '0')));

        Assert.Equal(severity, Severity(Detect([.. semesters]), RiskType.BehindPlan));
    }

    [Fact]
    public void Dismissal_is_a_risk_only_after_the_second_warning_and_the_summer_does_not_count()
    {
        SemesterFact first = Semester(0.9, Warning), second = Semester(0.8, Probation);
        var summer = Semester(0.8, Probation, Term.Summer);

        Assert.Null(Severity(Detect([first, second]), RiskType.DismissalRisk));
        Assert.Null(Severity(Detect([first, second, summer]), RiskType.DismissalRisk));
        Assert.Equal(RiskSeverity.High, Severity(Detect([first, second, summer, second]), RiskType.DismissalRisk));
        Assert.Equal(RiskSeverity.High, Severity(Detect([first, second, second, summer]), RiskType.DismissalRisk));
        Assert.Null(Severity(Detect([first, second, second, Semester(1.2)]), RiskType.DismissalRisk));
    }

    [Fact]
    public void The_text_leaves_the_decision_to_the_council()
    {
        var risk = Detect([Semester(0.8, Probation), Semester(0.8, Probation)])
            .Single(r => r.Type == RiskType.DismissalRisk);

        Assert.Contains("القرار لمجلس الكلية وحده", risk.Finding.ReasonText);
    }

    [Fact]
    public void Every_type_it_can_find_is_one_it_may_resolve()
    {
        Assert.DoesNotContain(RiskType.LowMidterm, RiskDetector.Types);
        Assert.DoesNotContain(RiskType.HighAbsence, RiskDetector.Types);
        var found = Detect(
            [Semester(0.8, Probation), Semester(0.8, Probation)], Attempts(7, AttemptOutcome.Failed, AttemptOutcome.Failed),
            [2], [Needing(5, [1])]);
        Assert.Equal(RiskDetector.Types.Order(), found.Select(r => r.Type).Order());
    }
}
