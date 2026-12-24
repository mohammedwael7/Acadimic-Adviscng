namespace AcademicAdvising.Domain.Registration.Rules;

/// <summary>The codes of section 4.1 of the Business Rules. The frontend and RuleOverrides use them too.</summary>
public static class RegistrationRuleCodes
{
    public const string NoAdvisor = "NO_ADVISOR";
    public const string PeriodOpen = "PERIOD_OPEN";
    public const string Duplicate = "DUPLICATE";
    public const string Offered = "OFFERED";
    public const string Capacity = "CAPACITY";
    public const string InCurriculum = "IN_CURRICULUM";
    public const string Level = "LEVEL";
    public const string AlreadyPassed = "ALREADY_PASSED";
    public const string Prereq = "PREREQ";
    public const string PrereqSameTerm = "PREREQ_SAME_TERM";
    public const string CreditMin = "CREDIT_MIN";
    public const string CreditMax = "CREDIT_MAX";

    /// <summary>Applies only when a registration period sets MaxCourses. The regulations give no number.</summary>
    public const string MaxCourses = "MAX_COURSES_PER_TERM";

    public const string ElectiveGroup = "ELECTIVE_GROUP";
    public const string SummerEligible = "SUMMER_ELIGIBLE";
    public const string NotRecommended = "NOT_RECOMMENDED";

    /// <summary>
    /// Stands in for any reason that would reveal the course's own result before the faculty publishes it. It is
    /// not in the Business Rules document yet.
    /// </summary>
    public const string AlreadyRegistered = "ALREADY_REGISTERED";

    /// <summary>
    /// Stands in for a reason that would reveal the result of another course before the faculty publishes it
    /// (BR-PUB-02). It is not in the Business Rules document yet.
    /// </summary>
    public const string NotAvailableNow = "NOT_AVAILABLE_NOW";
}
