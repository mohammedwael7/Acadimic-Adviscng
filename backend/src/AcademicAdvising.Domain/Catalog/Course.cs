using System.Diagnostics.CodeAnalysis;
using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.Organization;

namespace AcademicAdvising.Domain.Catalog;

public enum CourseScope
{
    Department,
    College,
    University,
}

/// <summary>A catalog course. It is defined once and can be used by many study plans.</summary>
public sealed class Course : IAuditable
{
    private readonly List<CoursePrerequisite> _prerequisites = [];

    private Course() { }

    public Course(
        string courseCode, string titleAr, byte creditHours, CourseScope courseScope, byte courseLevel,
        int? departmentId, byte lectureHours = 0, byte practicalHours = 0, byte? defaultTermParity = null,
        string? titleEn = null, string? codeVariant = null)
    {
        // University requirements have no owner department (Art. 9), every other course has one.
        Guard.That(courseScope == CourseScope.University == departmentId is null, Guard.InvalidValue,
            "Only university courses have no department.");
        CourseCode = Guard.Required(courseCode, 20, nameof(CourseCode));
        CodeVariant = Guard.Optional(codeVariant, 20, nameof(CodeVariant));
        Guard.That(!$"{CourseCode}{CodeVariant}".Contains('@'), Guard.InvalidValue,
            "The code of a course cannot contain '@'.");
        CourseScope = courseScope;
        CourseLevel = Guard.InRange<byte>(courseLevel, 1, 4, nameof(CourseLevel));
        DepartmentId = departmentId;
        Correct(titleAr, titleEn, creditHours, lectureHours, practicalHours, defaultTermParity);
    }

    public int CourseId { get; private set; }

    /// <summary>The code from Art. 24, such as "س 201".</summary>
    public string CourseCode { get; private set; } = null!;

    /// <summary>
    /// The regulations print some codes for two different courses. The second one has the code of its program
    /// here, and every other course has null. It is ours, so students see only <see cref="CourseCode"/>.
    /// </summary>
    public string? CodeVariant { get; private set; }

    /// <summary>Unique, unlike the official code: "ج 221", and "ج 221@ب" for the second course.</summary>
    public string CourseKey => CodeVariant is null ? CourseCode : $"{CourseCode}@{CodeVariant}";

    public string TitleAr { get; private set; } = null!;
    public string? TitleEn { get; private set; }

    /// <summary>
    /// The hours in the table of its department. A study plan can give the course other hours, and the plan's
    /// hours are the ones that count. Zero is allowed: the summer training is a course without credit hours.
    /// </summary>
    public byte CreditHours { get; private set; }

    public CourseScope CourseScope { get; private set; }
    public byte LectureHours { get; private set; }
    public byte PracticalHours { get; private set; }
    public byte CourseLevel { get; private set; }

    /// <summary>1 for the first term (odd last digit), 2 for the second (even), null for university courses.</summary>
    public byte? DefaultTermParity { get; private set; }

    public int? DepartmentId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? DescriptionAr { get; private set; }
    public string? LearningOutcomes { get; private set; }

    /// <summary>The course coordinator shown on the course page. For display only.</summary>
    public int? CoordinatorAdvisorId { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public Department? Department { get; private set; }
    public IReadOnlyCollection<CoursePrerequisite> Prerequisites => _prerequisites;

    /// <summary>A course with practical hours uses the 60/20/20 mark distribution (Art. 19).</summary>
    public bool HasPractical => PracticalHours > 0;

    /// <summary>
    /// Corrects the catalog entry. Study plans and finished enrollments keep their own hours.
    /// </summary>
    [MemberNotNull(nameof(TitleAr))]
    public void Correct(
        string titleAr, string? titleEn, byte creditHours, byte lectureHours, byte practicalHours,
        byte? defaultTermParity)
    {
        TitleAr = Guard.Required(titleAr, 200, nameof(TitleAr));
        TitleEn = Guard.Optional(titleEn, 200, nameof(TitleEn));
        CreditHours = creditHours;
        LectureHours = lectureHours;
        PracticalHours = practicalHours;
        DefaultTermParity = defaultTermParity is null
            ? null
            : Guard.InRange<byte>(defaultTermParity.Value, 1, 2, nameof(DefaultTermParity));
    }

    public void Describe(string? descriptionAr, string? learningOutcomes, int? coordinatorAdvisorId)
    {
        DescriptionAr = Guard.Optional(descriptionAr, int.MaxValue, nameof(DescriptionAr));
        LearningOutcomes = Guard.Optional(learningOutcomes, int.MaxValue, nameof(LearningOutcomes));
        CoordinatorAdvisorId = coordinatorAdvisorId;
    }

    public void Deactivate() => IsActive = false;
}
