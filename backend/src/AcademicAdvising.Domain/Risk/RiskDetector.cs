using System.Globalization;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;

namespace AcademicAdvising.Domain.Risk;

/// <param name="Type">The type of risk.</param>
/// <param name="ScopeKey">The course id for a risk about one course. Otherwise empty.</param>
/// <param name="Finding">What the student and the advisor read.</param>
public sealed record DetectedRisk(RiskType Type, string ScopeKey, RiskFinding Finding);

/// <summary>
/// Finds the risks of one student (Business Rules 9.2). The thresholds come from <see cref="RuleSet"/>. The
/// documents say when a risk gets worse, but not the severity it starts with, so Low and Medium only order the
/// lists. They decide nothing.
/// </summary>
public static class RiskDetector
{
    private const int TermsPerLevel = 2;
    private const byte LastLevel = 4;
    private const string SeeAdvisor = "راجع مرشدك الأكاديمي";

    /// <summary>
    /// The types this check decides, so an open one that it no longer finds has ended. LOW_MIDTERM and
    /// HIGH_ABSENCE belong to Phase 2.
    /// </summary>
    public static readonly IReadOnlySet<RiskType> Types = new HashSet<RiskType>
    {
        RiskType.LowCgpa, RiskType.WarningStatus, RiskType.RepeatedFailure, RiskType.MissingPrereq,
        RiskType.BehindPlan, RiskType.DismissalRisk,
    };

    public static IReadOnlyList<DetectedRisk> Detect(StudentFacts student, RuleSet rules) =>
    [
        .. LowCgpa(student.Semesters, rules),
        .. WarningStatus(student.ActiveWarnings),
        .. RepeatedFailure(student.Attempts, rules),
        .. MissingPrerequisite(student),
        .. BehindPlan(student.Semesters),
        .. DismissalRisk(student.Semesters, rules),
    ];

    /// <summary>A low CGPA, or a fall from the semester before. It is High when the low CGPA is repeated.</summary>
    private static IEnumerable<DetectedRisk> LowCgpa(IReadOnlyList<SemesterFact> semesters, RuleSet rules)
    {
        if (semesters.LastOrDefault() is not { CumulativeGpa: { } cgpa } last)
        {
            yield break;
        }

        // The standing already holds the threshold and the treatment of the summer (OQ-06).
        if (last.Standing != StandingCode.Good)
        {
            yield return Whole(RiskType.LowCgpa, new(
                last.Standing == StandingCode.Probation ? RiskSeverity.High : RiskSeverity.Medium,
                $"المعدل التراكمي {Number(cgpa)} أقل من الحد {Number(Threshold(rules))}",
                $"{SeeAdvisor} لوضع خطة ترفع المعدل", "CGPA", cgpa));
        }
        else if (last.FollowsPrevious && semesters.Count > 1 && semesters[^2].CumulativeGpa is { } previous
            && previous - cgpa >= rules.Decimal(AcademicRuleCodes.RiskCgpaDropMargin))
        {
            yield return Whole(RiskType.LowCgpa, new(
                RiskSeverity.Low, $"المعدل التراكمي انخفض من {Number(previous)} إلى {Number(cgpa)}",
                $"{SeeAdvisor} لمعرفة سبب الانخفاض", "CGPA", cgpa));
        }
    }

    private static IEnumerable<DetectedRisk> WarningStatus(IReadOnlyList<byte> activeWarnings)
    {
        if (activeWarnings.Count > 0)
        {
            var second = activeWarnings.Max() == 2;
            yield return Whole(RiskType.WarningStatus, new(
                second ? RiskSeverity.High : RiskSeverity.Medium,
                second ? "يوجد إنذار أكاديمي ثانٍ نشط" : "يوجد إنذار أكاديمي أول نشط", SeeAdvisor,
                "WARNING_NUMBER", activeWarnings.Max()));
        }
    }

    /// <summary>Ends when the student passes the course.</summary>
    private static IEnumerable<DetectedRisk> RepeatedFailure(IReadOnlyList<CourseAttempt> attempts, RuleSet rules)
    {
        var limit = rules.Int(AcademicRuleCodes.RiskRepeatFailCount);
        return from course in attempts.GroupBy(a => a.Course.CourseId)
               where course.All(a => a.Outcome != AttemptOutcome.Passed)
               let failures = course.Count(a => a.Outcome == AttemptOutcome.Failed)
               where failures >= limit
               select About(RiskType.RepeatedFailure, course.First().Course, new(
                   failures > limit ? RiskSeverity.High : RiskSeverity.Medium,
                   $"رسوب متكرر في مقرر {course.First().Course} (عدد المرات: {failures})",
                   "أعد المقرر في أول فصل يُطرح فيه، واستعن بمرشدك الأكاديمي", "FAIL_COUNT", failures));
    }

    /// <summary>
    /// A required course of this term that the student cannot register (Art. 13). It ends when the student
    /// registers the missing prerequisite.
    /// </summary>
    private static IEnumerable<DetectedRisk> MissingPrerequisite(StudentFacts student)
    {
        var passedOrPending = student.Attempts.Where(a => a.Outcome != AttemptOutcome.Failed)
            .Select(a => a.Course.CourseId).ToHashSet();
        foreach (var planned in student.TermCourses.Where(c => !passedOrPending.Contains(c.Course.CourseId)))
        {
            var missing = planned.Prerequisites
                .Where(oneOf => !oneOf.Any(p => passedOrPending.Contains(p.CourseId))).ToList();
            if (missing.Count > 0)
            {
                var names = string.Join("، ", missing.Select(oneOf => string.Join(" أو ", oneOf)));
                yield return About(RiskType.MissingPrereq, planned.Course, new(
                    RiskSeverity.Medium,
                    Shortened($"مقرر {planned.Course} في خطة هذا الفصل، ولا يمكن تسجيله قبل النجاح في: {names}", 500),
                    Shortened($"سجّل المتطلب الناقص أولًا: {names}", 300)));
            }
        }
    }

    /// <summary>
    /// The plan gives each level two terms, so a student who has studied both without meeting the conditions of
    /// Art. 10 is behind. A summer adds no term, but it can lift the level. High after two terms behind.
    /// </summary>
    private static IEnumerable<DetectedRisk> BehindPlan(IReadOnlyList<SemesterFact> semesters)
    {
        var (terms, termsBehind) = (0, 0);
        byte level = 1, expected = 1;
        foreach (var semester in semesters)
        {
            var regular = semester.Term != Term.Summer;
            terms += regular ? 1 : 0;
            level = semester.Level;
            expected = (byte)Math.Min(LastLevel, 1 + (terms / TermsPerLevel));
            termsBehind = level >= expected ? 0 : termsBehind + (regular ? 1 : 0);
        }

        if (termsBehind > 0)
        {
            yield return Whole(RiskType.BehindPlan, new(
                termsBehind >= 2 ? RiskSeverity.High : RiskSeverity.Medium,
                $"عدد الفصول المدروسة {terms}. المستوى الحالي {level}، والمتوقع حسب الخطة {expected}",
                $"{SeeAdvisor} لترتيب المقررات المطلوبة للانتقال إلى المستوى التالي", "LEVEL", level));
        }
    }

    /// <summary>
    /// The CGPA is still low after the second warning (Art. 22). Only the college council decides on dismissal.
    /// The chances of Art. 10-8 are not counted, because the regulations do not say how (OQ-07).
    /// </summary>
    private static IEnumerable<DetectedRisk> DismissalRisk(IReadOnlyList<SemesterFact> semesters, RuleSet rules)
    {
        var probation = semesters.Reverse().TakeWhile(s => s.Standing == StandingCode.Probation).ToList();
        if (probation.Count(s => s.Term != Term.Summer) >= 2)
        {
            var cgpa = probation[0].CumulativeGpa!.Value;
            yield return Whole(RiskType.DismissalRisk, new(
                RiskSeverity.High,
                $"المعدل التراكمي {Number(cgpa)} ما زال أقل من {Number(Threshold(rules))} بعد الإنذار الثاني. "
                    + "القرار لمجلس الكلية وحده",
                $"{SeeAdvisor} وشؤون الطلاب في أقرب وقت", "CGPA", cgpa));
        }
    }

    private static DetectedRisk Whole(RiskType type, RiskFinding finding) => new(type, "", finding);

    private static DetectedRisk About(RiskType type, CourseName course, RiskFinding finding) =>
        new(type, course.CourseId.ToString(CultureInfo.InvariantCulture), finding);

    private static decimal Threshold(RuleSet rules) => rules.Decimal(AcademicRuleCodes.LowCgpaThreshold);

    private static string Number(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Shortened(string text, int length) =>
        text.Length <= length ? text : $"{text[..(length - 1)]}…";
}
