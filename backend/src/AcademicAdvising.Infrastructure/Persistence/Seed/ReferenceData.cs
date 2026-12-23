using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Domain.AcademicPolicy.AcademicRuleCodes;

namespace AcademicAdvising.Infrastructure.Persistence.Seed;

/// <summary>
/// Fixed reference rows that the migration inserts. Every value comes from the 2015 regulations, read from
/// the page images, or from a recorded project decision. Study plans and courses are loaded separately (T28).
/// </summary>
internal static class ReferenceData
{
    // A fixed time, because a changing value would make every new migration rewrite these rows.
    private static readonly DateTime SeededAt = new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);

    public static void SeedReferenceData(this ModelBuilder modelBuilder)
    {
        SeedRoles(modelBuilder);
        SeedOrganization(modelBuilder);
        SeedCategories(modelBuilder);
        SeedGrades(modelBuilder);
        SeedStandings(modelBuilder);
        SeedRules(modelBuilder);
    }

    private static void SeedRoles(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Role>().HasData(
            Role(RoleName.Student, "الطالب"),
            Role(RoleName.AcademicAdvisor, "المرشد الأكاديمي"),
            Role(RoleName.ProgramCoordinator, "منسق البرنامج"),
            Role(RoleName.Admin, "مدير النظام"));

    private static object Role(RoleName name, string description) =>
        new { RoleId = (int)name, RoleName = name, RoleLevel = (byte)name, Description = description };

    /// <summary>Art. 1 (departments and programs), Art. 8 (divisions), Art. 11-4 (streaming), Art. 24 (letters).</summary>
    private static void SeedOrganization(ModelBuilder modelBuilder)
    {
        const int math = 1, physics = 2, chemistry = 3, botany = 4, zoology = 5, geology = 6;
        modelBuilder.Entity<Department>().HasData(
            Department(math, "ر", "قسم الرياضيات"),
            Department(physics, "ف", "قسم الفيزياء"),
            Department(chemistry, "ك", "قسم الكيمياء"),
            Department(botany, "ن", "قسم النبات"),
            Department(zoology, "ح", "قسم علم الحيوان"),
            Department(geology, "ج", "قسم الجيولوجيا"));

        const int mathDivision = 1, scienceDivision = 2;
        modelBuilder.Entity<Division>().HasData(
            new { DivisionId = mathDivision, Code = "MATH", NameAr = "شعبة الرياضيات", IsActive = true },
            new { DivisionId = scienceDivision, Code = "SCI", NameAr = "شعبة العلوم", IsActive = true });

        // Which divisions may choose the program.
        int[] fromMath = [mathDivision], fromScience = [scienceDivision], fromBoth = [mathDivision, scienceDivision];
        (int Department, string Code, string NameAr, int[] Divisions)[] programs =
        [
            (math, "ر", "رياضيات", fromMath),
            (math, "س", "علوم حاسب", fromMath),
            (math, @"ر\ص", @"رياضيات \ إحصاء", fromMath),
            (math, @"ر\س", @"رياضيات \ علوم حاسب", fromMath),
            (math, @"ر\ف", @"رياضيات \ فيزياء", fromMath),
            (physics, "ف", "فيزياء", fromMath),
            (physics, @"ف\فح", @"فيزياء \ فيزياء حيوية", fromMath),
            (physics, @"ف\س", @"فيزياء \ علوم حاسب", fromMath),
            (physics, @"ف\ك", @"فيزياء \ كيمياء", fromMath),
            (chemistry, "ك", "كيمياء", fromBoth),
            (chemistry, "كح", "كيمياء حيوية", fromScience),
            (chemistry, @"ك\كح", @"كيمياء \ كيمياء حيوية", fromScience),
            (chemistry, @"ك\س", @"كيمياء \ علوم حاسب", fromBoth),
            (botany, "ن", "نبات", fromScience),
            (botany, "م", "ميكروبيولوجي", fromScience),
            (botany, "تح", "تقنية حيوية", fromScience),
            (botany, @"م\ك", @"ميكروبيولوجي \ كيمياء", fromScience),
            (botany, @"ن\ك", @"نبات \ كيمياء", fromScience),
            (zoology, "ح", "علم الحيوان", fromScience),
            (zoology, "ش", "علم الحشرات", fromScience),
            (zoology, "أم", "استزراع مائي", fromScience),
            (zoology, "ب", "علوم بيئية", fromScience),
            (zoology, @"ح\ك", @"حيوان \ كيمياء", fromScience),
            (zoology, @"ش\ك", @"حشرات \ كيمياء", fromScience),
            (geology, "ج", "جيولوجيا", fromScience),
            (geology, "جف", "جيوفيزياء", fromScience),
            (geology, "بم", "جيولوجيا البترول والمياه", fromScience),
            (geology, @"ج\ك", @"جيولوجيا \ كيمياء", fromScience),
        ];

        modelBuilder.Entity<AcademicProgram>().HasData(programs.Select((p, index) => new
        {
            ProgramId = index + 1,
            DepartmentId = p.Department,
            p.Code,
            p.NameAr,
            ProgramType = p.Code.Contains('\\') ? ProgramType.Double : ProgramType.Single,
            IsActive = true,
            CreatedAt = SeededAt,
        }));
        modelBuilder.Entity<ProgramDivision>().HasData(programs.SelectMany((p, index) =>
            p.Divisions.Select(division => new { DivisionId = division, ProgramId = index + 1 })));
    }

    private static object Department(int id, string code, string nameAr) =>
        new { DepartmentId = id, Code = code, NameAr = nameAr, IsActive = true, CreatedAt = SeededAt };

    private static void SeedCategories(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<RequirementCategory>().HasData(
            Category(1, "UNIV", "متطلبات الجامعة", "University requirements"),
            Category(2, "COLL", "متطلبات الكلية", "College requirements"),
            Category(3, "MAJOR", "متطلبات التخصص", "Major requirements"),
            Category(4, "ELECT", "المقررات الاختيارية", "Elective courses"),
            Category(5, "GRADPROJ", "بحث التخرج", "Graduation research"));

    private static object Category(int id, string code, string nameAr, string nameEn) =>
        new { CategoryId = id, Code = code, NameAr = nameAr, NameEn = nameEn, DisplayOrder = (byte)id };

    /// <summary>Art. 20-1.</summary>
    private static void SeedGrades(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<GradeScale>().HasData(
            Passing("أ", "ممتاز", 85m, 100m, 3.5m, 5.0m),
            Passing("ب", "جيد جداً", 75m, 84m, 2.5m, 3.4m),
            Passing("ج", "جيد", 65m, 74m, 1.5m, 2.4m),
            Passing("د", "مقبول", 60m, 64m, 1.0m, 1.4m),
            Failing(GradeScale.Failed, "راسب"),
            Failing(GradeScale.Absent, "راسب"),
            Failing(GradeScale.Deprived, "محروم"));

    private static object Passing(
        string letter, string nameAr, decimal minPct, decimal maxPct, decimal minPoints, decimal maxPoints) => new
        {
            GradeLetter = letter,
            NameAr = nameAr,
            MinPct = (decimal?)minPct,
            MaxPct = (decimal?)maxPct,
            MinPoints = minPoints,
            MaxPoints = maxPoints,
            IsPassing = true,
            CountsInGpa = true,
        };

    private static object Failing(string letter, string nameAr) => new
    {
        GradeLetter = letter,
        NameAr = nameAr,
        MinPoints = 0m,
        MaxPoints = 0m,
        IsPassing = false,
        CountsInGpa = true,
    };

    /// <summary>Art. 14 and 22.</summary>
    private static void SeedStandings(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<AcademicStanding>().HasData(
            Standing(StandingCode.Good, "منتظم", "Good standing", 1.00m, maxCreditLoad: 19),
            Standing(StandingCode.Warning, "إنذار أول", "First warning", 0m, maxCreditLoad: 14),
            Standing(StandingCode.Probation, "إنذار ثانٍ - مراقب أكاديمياً", "Second warning - on probation", 0m,
                maxCreditLoad: 14));

    private static object Standing(
        StandingCode code, string nameAr, string nameEn, decimal minCgpa, byte maxCreditLoad) => new
        {
            StandingCode = code,
            NameAr = nameAr,
            NameEn = nameEn,
            MinCgpa = minCgpa,
            MaxCreditLoad = maxCreditLoad,
            MinCreditLoad = (byte)14,
            IsActive = true,
        };

    /// <summary>
    /// Business Rules document, section 12. Two kinds of rows are left out. Absence and coursework values
    /// belong to Phase 2. Values the regulations do not set (such as MAX_COURSES_PER_TERM) have no row, because
    /// RuleValue is required: no row means no limit.
    /// </summary>
    private static void SeedRules(ModelBuilder modelBuilder)
    {
        const string owner = "OWNER", assumption = "ASSUMPTION";
        (string Code, RuleValueType Type, string Value, string Source)[] rules =
        [
            (MinCreditLoad, RuleValueType.Int, "14", "Art.14"),
            (MaxCreditLoad, RuleValueType.Int, "19", "Art.14"),
            (MaxCreditLoadLowCgpa, RuleValueType.Int, "14", "Art.14"),
            (ProbationCreditLoad, RuleValueType.Int, "14", "Art.22"),
            (LastSemesterExtraCredits, RuleValueType.Int, "3", "Art.14"),
            (SummerMaxCredits, RuleValueType.Int, "6", "Art.6"),
            (LowCgpaThreshold, RuleValueType.Decimal, "1.0", "Art.22"),
            (MinCgpaGraduation, RuleValueType.Decimal, "1.0", "Art.20"),
            (HonorsCgpa, RuleValueType.Decimal, "3.0", "Art.21"),
            (TotalCredits, RuleValueType.Int, "146", "Art.9"),
            (UniversityCredits, RuleValueType.Int, "8", "Art.9"),
            (CollegeCredits, RuleValueType.Int, "30", "Art.9"),
            (MajorCredits, RuleValueType.Int, "108", "Art.9"),
            (Level2MinCourses, RuleValueType.Int, "8", "Art.10"),
            (Level2MinCredits, RuleValueType.Int, "24", "Art.10"),
            (Level3MinCourses, RuleValueType.Int, "10", "Art.10"),
            (Level3MinCredits, RuleValueType.Int, "30", "Art.10"),
            (Level4MinCourses, RuleValueType.Int, "10", "Art.10"),
            (Level4MinCredits, RuleValueType.Int, "30", "Art.10"),
            (MinPassTotalPct, RuleValueType.Int, "60", "Art.19"),
            (MinPassFinalTheoryPct, RuleValueType.Int, "30", "Art.19"),
            (AddDropLastWeek, RuleValueType.Int, "1", "Art.15"),
            (MidtermWeek, RuleValueType.Int, "7", "Art.18"),
            (MaxSuspensionSemesters, RuleValueType.Int, "4", "Art.10"),
            (MaxAbsenceSemesters, RuleValueType.Int, "2", "Art.10"),
            (MaxStreamingPreferences, RuleValueType.Int, "10", owner),
            (StreamingCapacity, RuleValueType.Int, "60", owner),
            (ImprovementPlanMaxCourses, RuleValueType.Int, "2", owner),
            (SummerOnlyForRetake, RuleValueType.Bool, "false", assumption),
            (CgpaFailCountMode, RuleValueType.String, "FailOnce_PlusPass", "Art.20-2"),
            (RiskCgpaDropMargin, RuleValueType.Decimal, "0.30", assumption),
            (RiskRepeatFailCount, RuleValueType.Int, "2", assumption),
            (FinalTheoryMax, RuleValueType.Int, "70", "Art.19"),
            (FinalTheoryMaxWithPractical, RuleValueType.Int, "60", "Art.19"),
            (FinalPracticalMax, RuleValueType.Int, "20", "Art.19"),
        ];

        modelBuilder.Entity<AcademicRule>().HasData(rules.Select((r, index) => new
        {
            RuleId = index + 1,
            RuleCode = r.Code,
            ValueType = r.Type,
            RuleValue = r.Value,
            SourceRef = r.Source,

            // CGPA_FAIL_COUNT_MODE names an article, but it is our reading of it and not its text.
            IsOfficial = r.Source.StartsWith("Art.", StringComparison.Ordinal) && r.Code != CgpaFailCountMode,
            IsActive = true,
            CreatedAt = SeededAt,
        }));
    }
}
