namespace AcademicAdvising.Domain.Recommendations;

/// <summary>Why a course is in the suggested plan. The first four names come from the data dictionary.</summary>
public static class RecommendationReasonCodes
{
    public const string FailedRetake = "FAILED_RETAKE";
    public const string PrerequisiteFirst = "PREREQ_FIRST";
    public const string PlanNext = "PLAN_NEXT";

    /// <summary>A required course of an earlier level or term, so the graduation waits for it.</summary>
    public const string GraduationDelay = "GRAD_DELAY";

    public const string Elective = "ELECTIVE";
}
