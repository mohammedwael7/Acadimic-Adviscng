using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.Organization;

namespace AcademicAdvising.Domain.Curriculum;

public enum StudyPlanStatus
{
    Draft,
    Active,
    Retired,
}

/// <summary>
/// A version of a study plan, either for a division (Level 1) or for a program (Levels 2 to 4).
/// Its content can change only while it is a draft, because students stay on the version they started with (Art. 29).
/// </summary>
public sealed class StudyPlan : IAuditable
{
    private readonly List<StudyPlanCourse> _courses = [];
    private readonly List<PlanElectiveGroup> _electiveGroups = [];
    private readonly List<GraduationRequirement> _requirements = [];

    private StudyPlan() { }

    public int StudyPlanId { get; private set; }
    public int? ProgramId { get; private set; }
    public string PlanName { get; private set; } = null!;
    public int? DivisionId { get; private set; }
    public short VersionNo { get; private set; }

    /// <summary>The regulations or the council decision behind this version.</summary>
    public string? RegulationRef { get; private set; }

    public int EffectiveFromSemesterId { get; private set; }
    public int? EffectiveToSemesterId { get; private set; }
    public StudyPlanStatus Status { get; private set; }
    public short TotalRequiredCredits { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public AcademicProgram? Program { get; private set; }
    public Division? Division { get; private set; }
    public IReadOnlyCollection<StudyPlanCourse> Courses => _courses;
    public IReadOnlyCollection<PlanElectiveGroup> ElectiveGroups => _electiveGroups;
    public IReadOnlyCollection<GraduationRequirement> Requirements => _requirements;

    public static StudyPlan ForProgram(
        int programId, string planName, short versionNo, int effectiveFromSemesterId, short totalRequiredCredits,
        string? regulationRef = null) =>
        Create(programId, null, planName, versionNo, effectiveFromSemesterId, totalRequiredCredits, regulationRef);

    public static StudyPlan ForDivision(
        int divisionId, string planName, short versionNo, int effectiveFromSemesterId, short totalRequiredCredits,
        string? regulationRef = null) =>
        Create(null, divisionId, planName, versionNo, effectiveFromSemesterId, totalRequiredCredits, regulationRef);

    private static StudyPlan Create(
        int? programId, int? divisionId, string planName, short versionNo, int effectiveFromSemesterId,
        short totalRequiredCredits, string? regulationRef) => new()
        {
            ProgramId = programId,
            DivisionId = divisionId,
            PlanName = Guard.Required(planName, 150, nameof(PlanName)),
            VersionNo = Guard.InRange<short>(versionNo, 1, short.MaxValue, nameof(VersionNo)),
            EffectiveFromSemesterId = effectiveFromSemesterId,
            TotalRequiredCredits = Guard.InRange<short>(
            totalRequiredCredits, 1, short.MaxValue, nameof(TotalRequiredCredits)),
            RegulationRef = Guard.Optional(regulationRef, 100, nameof(RegulationRef)),
        };

    public PlanElectiveGroup AddElectiveGroup(string nameAr, byte requiredCredits, byte? requiredCourses = null)
    {
        EnsureDraft();
        var group = new PlanElectiveGroup(nameAr, requiredCredits, requiredCourses);
        _electiveGroups.Add(group);
        return group;
    }

    public void AddRequiredCourse(int courseId, int categoryId, byte creditHours, byte? level, byte? term) =>
        AddCourse(new StudyPlanCourse(courseId, categoryId, null, creditHours, level, term));

    public void AddElectiveCourse(
        int courseId, int categoryId, PlanElectiveGroup group, byte creditHours, byte? level, byte? term)
    {
        Guard.That(_electiveGroups.Contains(group), Guard.InvalidValue,
            "The elective group belongs to another study plan.");
        AddCourse(new StudyPlanCourse(courseId, categoryId, group, creditHours, level, term));
    }

    /// <summary>The course needs one of these courses, besides its other prerequisites.</summary>
    public void AddPrerequisite(int courseId, IReadOnlyCollection<int> oneOf) =>
        DraftCourse(courseId).AddPrerequisite(oneOf);

    public void NoteUnknownPrerequisites(int courseId, string codes) =>
        DraftCourse(courseId).NoteUnknownPrerequisites(codes);

    public void SetRequirement(int categoryId, short minCredits)
    {
        EnsureDraft();
        Guard.That(_requirements.All(r => r.CategoryId != categoryId), "DUPLICATE_CATEGORY",
            "The plan already has a requirement for this category.");
        _requirements.Add(new GraduationRequirement(categoryId, minCredits));
    }

    public void Activate()
    {
        Guard.State(Status == StudyPlanStatus.Draft, Status, "activate the study plan");
        Status = StudyPlanStatus.Active;
    }

    public void Retire(int lastSemesterId)
    {
        Guard.State(Status == StudyPlanStatus.Active, Status, "retire the study plan");
        Status = StudyPlanStatus.Retired;
        EffectiveToSemesterId = lastSemesterId;
    }

    private void AddCourse(StudyPlanCourse course)
    {
        EnsureDraft();
        Guard.That(_courses.All(c => c.CourseId != course.CourseId), "DUPLICATE_COURSE",
            "The course is already in the plan.");
        _courses.Add(course);
    }

    private StudyPlanCourse DraftCourse(int courseId)
    {
        EnsureDraft();
        return _courses.SingleOrDefault(c => c.CourseId == courseId)
            ?? throw new DomainException(Guard.InvalidValue, "The course is not in the plan.");
    }

    private void EnsureDraft() => Guard.State(Status == StudyPlanStatus.Draft, Status, "edit the study plan");
}
