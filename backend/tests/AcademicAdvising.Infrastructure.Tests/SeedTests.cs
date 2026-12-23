using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Organization;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>Expected values are typed here from the regulations, not read from the seed code.</summary>
[Trait("Task", "T03.13")]
public sealed class SeedTests(SqlServerFixture fixture) : DatabaseTest(fixture)
{
    [Fact]
    public async Task There_are_four_roles_with_their_levels()
    {
        var roles = await Db.Roles.ToDictionaryAsync(r => r.RoleName, r => (int)r.RoleLevel, Token);

        Assert.Equal(4, roles.Count);
        Assert.Equal(1, roles[RoleName.Student]);
        Assert.Equal(2, roles[RoleName.AcademicAdvisor]);
        Assert.Equal(3, roles[RoleName.ProgramCoordinator]);
        Assert.Equal(4, roles[RoleName.Admin]);
    }

    [Theory]
    [InlineData("ر", 5)]
    [InlineData("ف", 4)]
    [InlineData("ك", 4)]
    [InlineData("ن", 5)]
    [InlineData("ح", 6)]
    [InlineData("ج", 4)]
    public async Task Each_department_has_its_programs_from_article_1(string department, int programs) =>
        Assert.Equal(programs, await Db.Programs.CountAsync(p => p.Department.Code == department, Token));

    [Fact]
    public async Task There_are_15_single_and_13_double_active_programs()
    {
        Assert.Equal(6, await Db.Departments.CountAsync(Token));
        Assert.Equal(15, await Db.Programs.CountAsync(p => p.IsActive && p.ProgramType == ProgramType.Single, Token));
        Assert.Equal(13, await Db.Programs.CountAsync(p => p.IsActive && p.ProgramType == ProgramType.Double, Token));
    }

    [Theory]
    [InlineData("MATH", @"ر,س,ر\ص,ر\س,ر\ف,ف,ف\فح,ف\س,ف\ك,ك,ك\س")]
    [InlineData("SCI", @"ك,كح,ك\كح,ك\س,ن,م,تح,ن\ك,م\ك,ح,ش,أم,ب,ح\ك,ش\ك,ج,جف,بم,ج\ك")]
    public async Task Each_division_can_choose_its_programs_from_article_11(string division, string codes)
    {
        var actual = await Db.ProgramDivisions.Where(d => d.Division.Code == division)
            .Select(d => d.Program.Code).ToListAsync(Token);

        Assert.Equal(codes.Split(',').Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("أ", 85, 100, 3.5, 5.0, true)]
    [InlineData("ب", 75, 84, 2.5, 3.4, true)]
    [InlineData("ج", 65, 74, 1.5, 2.4, true)]
    [InlineData("د", 60, 64, 1.0, 1.4, true)]
    [InlineData("ر", null, null, 0, 0, false)]
    [InlineData("غ", null, null, 0, 0, false)]
    [InlineData("مح", null, null, 0, 0, false)]
    public async Task Grades_match_article_20(
        string letter, int? minPct, int? maxPct, double minPoints, double maxPoints, bool passing)
    {
        var grade = await Db.GradeScales.SingleAsync(g => g.GradeLetter == letter, Token);

        Assert.Equal(minPct, grade.MinPct);
        Assert.Equal(maxPct, grade.MaxPct);
        Assert.Equal((decimal)minPoints, grade.MinPoints);
        Assert.Equal((decimal)maxPoints, grade.MaxPoints);
        Assert.Equal(passing, grade.IsPassing);
        Assert.True(grade.CountsInGpa);
    }

    [Fact]
    public async Task There_is_no_withdrawn_grade() => Assert.Equal(7, await Db.GradeScales.CountAsync(Token));

    [Theory]
    [InlineData(StandingCode.Good, 1.0, 19)]
    [InlineData(StandingCode.Warning, 0, 14)]
    [InlineData(StandingCode.Probation, 0, 14)]
    public async Task Standings_match_articles_14_and_22(StandingCode code, double minCgpa, int maxLoad)
    {
        var standing = await Db.AcademicStandings.SingleAsync(s => s.StandingCode == code, Token);

        Assert.Equal((decimal)minCgpa, standing.MinCgpa);
        Assert.Equal(maxLoad, standing.MaxCreditLoad);
        Assert.Equal(14, standing.MinCreditLoad);
    }

    [Theory]
    [InlineData("MIN_CREDIT_LOAD", "14", "Art.14", true)]
    [InlineData("MAX_CREDIT_LOAD", "19", "Art.14", true)]
    [InlineData("LAST_SEMESTER_EXTRA_CREDITS", "3", "Art.14", true)]
    [InlineData("SUMMER_MAX_CREDITS", "6", "Art.6", true)]
    [InlineData("LOW_CGPA_THRESHOLD", "1.0", "Art.22", true)]
    [InlineData("HONORS_CGPA", "3.0", "Art.21", true)]
    [InlineData("TOTAL_CREDITS", "146", "Art.9", true)]
    [InlineData("LEVEL2_MIN_CREDITS", "24", "Art.10", true)]
    [InlineData("MIN_PASS_TOTAL_PCT", "60", "Art.19", true)]
    [InlineData("MIN_PASS_FINAL_THEORY_PCT", "30", "Art.19", true)]
    [InlineData("FINAL_THEORY_MAX", "70", "Art.19", true)]
    [InlineData("FINAL_THEORY_MAX_WITH_PRACTICAL", "60", "Art.19", true)]
    [InlineData("FINAL_PRACTICAL_MAX", "20", "Art.19", true)]
    [InlineData("STREAMING_CAPACITY", "60", "OWNER", false)]
    [InlineData("MAX_STREAMING_PREFERENCES", "10", "OWNER", false)]
    [InlineData("IMPROVEMENT_PLAN_MAX_COURSES", "2", "OWNER", false)]
    [InlineData("CGPA_FAIL_COUNT_MODE", "FailOnce_PlusPass", "Art.20-2", false)]
    public async Task Rules_have_their_value_and_source(string code, string value, string source, bool official)
    {
        var rule = await Db.AcademicRules.SingleAsync(r => r.RuleCode == code, Token);

        Assert.Equal((value, source, official), (rule.RuleValue, rule.SourceRef, rule.IsOfficial));
        Assert.Null(rule.ProgramId);
    }

    [Fact]
    public async Task Credit_categories_add_up_to_the_total()
    {
        var rules = await Db.AcademicRules.ToDictionaryAsync(r => r.RuleCode, Token);

        Assert.Equal(rules["TOTAL_CREDITS"].AsInt(),
            rules["UNIVERSITY_CREDITS"].AsInt() + rules["COLLEGE_CREDITS"].AsInt() + rules["MAJOR_CREDITS"].AsInt());
    }

    [Fact]
    public async Task Requirement_categories_are_the_five_documented_codes() =>
        Assert.Equal(["UNIV", "COLL", "MAJOR", "ELECT", "GRADPROJ"],
            await Db.RequirementCategories.OrderBy(c => c.DisplayOrder).Select(c => c.Code).ToListAsync(Token));
}
