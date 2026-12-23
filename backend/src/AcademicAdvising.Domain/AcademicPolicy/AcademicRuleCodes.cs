namespace AcademicAdvising.Domain.AcademicPolicy;

/// <summary>Codes of the seeded <see cref="AcademicRule"/> rows. The values live only in the database.</summary>
public static class AcademicRuleCodes
{
    public const string MinCreditLoad = "MIN_CREDIT_LOAD";
    public const string MaxCreditLoad = "MAX_CREDIT_LOAD";
    public const string MaxCreditLoadLowCgpa = "MAX_CREDIT_LOAD_LOW_CGPA";
    public const string ProbationCreditLoad = "PROBATION_CREDIT_LOAD";
    public const string LastSemesterExtraCredits = "LAST_SEMESTER_EXTRA_CREDITS";
    public const string SummerMaxCredits = "SUMMER_MAX_CREDITS";
    public const string LowCgpaThreshold = "LOW_CGPA_THRESHOLD";
    public const string MinCgpaGraduation = "MIN_CGPA_GRADUATION";
    public const string HonorsCgpa = "HONORS_CGPA";
    public const string TotalCredits = "TOTAL_CREDITS";
    public const string UniversityCredits = "UNIVERSITY_CREDITS";
    public const string CollegeCredits = "COLLEGE_CREDITS";
    public const string MajorCredits = "MAJOR_CREDITS";
    public const string Level2MinCourses = "LEVEL2_MIN_COURSES";
    public const string Level2MinCredits = "LEVEL2_MIN_CREDITS";
    public const string Level3MinCourses = "LEVEL3_MIN_COURSES";
    public const string Level3MinCredits = "LEVEL3_MIN_CREDITS";
    public const string Level4MinCourses = "LEVEL4_MIN_COURSES";
    public const string Level4MinCredits = "LEVEL4_MIN_CREDITS";
    public const string MinPassTotalPct = "MIN_PASS_TOTAL_PCT";
    public const string MinPassFinalTheoryPct = "MIN_PASS_FINAL_THEORY_PCT";
    public const string FinalTheoryMax = "FINAL_THEORY_MAX";
    public const string FinalTheoryMaxWithPractical = "FINAL_THEORY_MAX_WITH_PRACTICAL";
    public const string FinalPracticalMax = "FINAL_PRACTICAL_MAX";
    public const string AddDropLastWeek = "ADD_DROP_LAST_WEEK";
    public const string MidtermWeek = "MIDTERM_WEEK";
    public const string MaxSuspensionSemesters = "MAX_SUSPENSION_SEMESTERS";
    public const string MaxAbsenceSemesters = "MAX_ABSENCE_SEMESTERS";
    public const string MaxStreamingPreferences = "MAX_STREAMING_PREFERENCES";
    public const string StreamingCapacity = "STREAMING_CAPACITY";
    public const string ImprovementPlanMaxCourses = "IMPROVEMENT_PLAN_MAX_COURSES";
    public const string SummerOnlyForRetake = "SUMMER_ONLY_FOR_RETAKE";
    public const string CgpaFailCountMode = "CGPA_FAIL_COUNT_MODE";
    public const string RiskCgpaDropMargin = "RISK_CGPA_DROP_MARGIN";
    public const string RiskRepeatFailCount = "RISK_REPEAT_FAIL_COUNT";
}
