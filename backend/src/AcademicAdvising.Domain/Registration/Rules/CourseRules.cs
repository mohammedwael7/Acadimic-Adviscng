using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Curriculum;

namespace AcademicAdvising.Domain.Registration.Rules;

// The conditions of each course. A course that the student keeps in the add/drop week was checked when it was
// registered, so most rules look at the added courses only.

internal sealed class DuplicateRule() : RegistrationRule(RegistrationRuleCodes.Duplicate)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change) =>
        change.Repeated.Select(id => Fail($"المقرر {change.Facts.CodeOf(id)} مسجل بالفعل في هذا الفصل", id));
}

/// <summary>
/// A course taken before waits for its published result, whatever it is. Only then can a failed course be taken
/// again: opening it earlier would tell the student about the failure (BR-PUB-02, decided by the college).
/// </summary>
internal sealed class AwaitedResultRule() : RegistrationRule(RegistrationRuleCodes.AlreadyRegistered)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change) =>
        change.Added.Where(change.Facts.AwaitedCourseIds.Contains)
            .Select(id => Awaiting(change.Facts, id));
}

internal sealed class OfferedRule() : RegistrationRule(RegistrationRuleCodes.Offered)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change) =>
        change.Added.Where(id => change.Facts.Courses.GetValueOrDefault(id)?.Offer is null)
            .Select(id => Fail($"المقرر {change.Facts.CodeOf(id)} غير مطروح في هذا الفصل", id));
}

internal sealed class CapacityRule() : RegistrationRule(RegistrationRuleCodes.Capacity)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change) =>
        change.Added.Where(id => change.Facts.Courses.GetValueOrDefault(id)?.Offer?.SeatsLeft <= 0)
            .Select(id => Fail($"لا توجد أماكن متاحة في المقرر {change.Facts.CodeOf(id)}", id));
}

/// <summary>Art. 9.</summary>
internal sealed class InCurriculumRule() : RegistrationRule(RegistrationRuleCodes.InCurriculum)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change) =>
        change.Added.Except(change.AddedFromPlan.Select(c => c.CourseId))
            .Select(id => Fail($"المقرر {change.Facts.CodeOf(id)} ليس في خطتك الدراسية", id));
}

/// <summary>Art. 10-5. A university requirement has no level, so it can be taken at any time.</summary>
internal sealed class LevelRule() : RegistrationRule(RegistrationRuleCodes.Level)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change) =>
        change.AddedFromPlan.Where(c => c.Level > change.Facts.AcademicLevel)
            .Select(c => Fail(
                $"المقرر {change.Facts.CodeOf(c.CourseId)} من المستوى {c.Level}، وأنت في المستوى "
                + $"{change.Facts.AcademicLevel}",
                c.CourseId));
}

internal sealed class AlreadyPassedRule() : RegistrationRule(RegistrationRuleCodes.AlreadyPassed)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change) =>
        change.Added.Where(change.Facts.PassedCourseIds.Contains)
            .Select(id => FailBecauseOf([id], change.Facts, $"اجتزت المقرر {change.Facts.CodeOf(id)} من قبل", id));
}

/// <summary>
/// Art. 13. It also looks at the kept courses: dropping a prerequisite must not leave behind the course that
/// was allowed beside it.
/// </summary>
internal sealed class PrerequisiteRule() : RegistrationRule(RegistrationRuleCodes.Prereq)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change)
    {
        var facts = change.Facts;
        foreach (var id in change.Requested)
        {
            var missing = change.MissingPrerequisites(id).Where(oneOf => !oneOf.Intersect(change.Semester).Any())
                .ToList();
            if (missing.Count > 0)
            {
                yield return FailBecauseOf(missing.SelectMany(oneOf => oneOf), facts,
                    $"المقرر {facts.CodeOf(id)} يتطلب اجتياز: {facts.CodesOf(missing)}{Unreachable(facts, missing)}", id);
            }
        }

        // The regulations do not say what these codes mean. Blocking or silence would both be an invented answer.
        foreach (var id in change.Added)
        {
            if (facts.Courses.GetValueOrDefault(id)?.UnknownPrerequisites is { } codes)
            {
                yield return new(Code, ValidationSeverity.Warning,
                    $"المقرر {facts.CodeOf(id)} له متطلب غير معرف في اللائحة ({codes})، ولم يتم التحقق منه", id);
            }
        }
    }

    /// <summary>
    /// Names the prerequisites that the student's own plan does not offer, because the student cannot solve that
    /// alone.
    /// </summary>
    private static string Unreachable(RegistrationFacts facts, IEnumerable<IReadOnlyList<int>> missing)
    {
        var plan = facts.Curriculum.Courses.Select(c => c.CourseId).ToHashSet();
        var outside = missing.Where(oneOf => !oneOf.Any(plan.Contains)).SelectMany(oneOf => oneOf).Distinct()
            .Select(id => $"{facts.CodeOf(id)} ({facts.Courses.GetValueOrDefault(id)?.Title})").ToList();
        return outside.Count == 0 ? "" : $". هذا المتطلب ليس في خطتك الدراسية: {string.Join("، ", outside)}";
    }
}

/// <summary>Art. 13-4. The college council can allow it for a graduating student.</summary>
internal sealed class PrerequisiteSameTermRule() : RegistrationRule(RegistrationRuleCodes.PrereqSameTerm)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change) =>
        change.Facts.OverrideOf(Code) is not null
            ? []
            : change.Requested.Select(id => (Id: id, Missing: Beside(change, id))).Where(c => c.Missing.Count > 0)
                .Select(c => FailBecauseOf(c.Missing, change.Facts,
                    $"لا يُسجل المقرر {change.Facts.CodeOf(c.Id)} مع متطلبه في نفس الفصل: "
                    + string.Join("، ", c.Missing.Select(change.Facts.CodeOf)),
                    c.Id));

    /// <summary>The unpassed prerequisites that the student takes in the same semester.</summary>
    public static IReadOnlyList<int> Beside(RegistrationChange change, int courseId) =>
        [.. change.MissingPrerequisites(courseId).SelectMany(oneOf => oneOf).Intersect(change.Semester)];
}

/// <summary>
/// Art. 9. A choice such as "two of six" is full when the other courses already fill it. Failed courses do not
/// count, so a student may replace one.
/// </summary>
internal sealed class ElectiveGroupRule() : RegistrationRule(RegistrationRuleCodes.ElectiveGroup)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change)
    {
        var facts = change.Facts;
        foreach (var course in change.AddedFromPlan.Where(c => c.ElectiveGroupId is not null))
        {
            var others = facts.Curriculum.Courses
                .Where(c => c.ElectiveGroupId == course.ElectiveGroupId && c.CourseId != course.CourseId
                    && (facts.PassedCourseIds.Contains(c.CourseId) || change.Semester.Contains(c.CourseId)))
                .ToList();
            var group = facts.Curriculum.Groups.Single(g => g.ElectiveGroupId == course.ElectiveGroupId);
            if (CurriculumMap.IsFilled(group, others))
            {
                yield return FailBecauseOf(
                    others.Select(c => c.CourseId).Where(facts.PassedCourseIds.Contains), facts,
                    $"المقرر {facts.CodeOf(course.CourseId)} زيادة عن المطلوب من مجموعته الاختيارية", course.CourseId);
            }
        }
    }
}

/// <summary>Art. 6. The limit of the hours belongs to this rule too.</summary>
internal sealed class SummerEligibleRule() : RegistrationRule(RegistrationRuleCodes.SummerEligible)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change)
    {
        var facts = change.Facts;
        if (facts.Term != Term.Summer)
        {
            yield break;
        }

        // OQ-09: a new course is allowed unless the faculty limits the summer to retakes.
        var onlyRetakes = facts.Rules.Bool(AcademicRuleCodes.SummerOnlyForRetake);
        foreach (var id in change.Added.Where(id => !facts.FailedCourseIds.Contains(id)))
        {
            if (onlyRetakes || facts.Courses.GetValueOrDefault(id)?.Offer is { OnlyForRetake: true })
            {
                yield return FailBecauseOf(
                    [id], facts, $"المقرر {facts.CodeOf(id)} متاح في الصيفي لإعادة الراسب فقط", id);
            }
        }

        // The hours of a single course are not a reason to call it unsuitable.
        var max = CreditLimits.Of(facts).Max;
        if (change.TotalCredits > max)
        {
            yield return Fail($"العبء {change.TotalCredits} ساعة، والحد الأقصى في الصيفي {max} ساعة");
        }
    }
}

internal sealed class NotRecommendedRule() : RegistrationRule(RegistrationRuleCodes.NotRecommended)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change) =>
        change.Facts.SuggestedCourseIds is not { } suggested
            ? []
            : change.Added.Where(id => !suggested.Contains(id)).Select(id => new RuleFinding(
                Code, ValidationSeverity.Warning, $"المقرر {change.Facts.CodeOf(id)} خارج التوصيات", id));
}
