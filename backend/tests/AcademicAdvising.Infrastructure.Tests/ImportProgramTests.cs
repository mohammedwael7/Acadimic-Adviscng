using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>The real program files, together with Level 1, in a real database.</summary>
[Trait("Task", "T28.6")]
[Trait("Gate", "T28")]
public sealed class ImportProgramTests(SqlServerFixture fixture) : ImportTest(fixture)
{
    private static readonly string Programs = Path.Combine(AppContext.BaseDirectory, "data", "programs");

    [Fact]
    public async Task The_28_programs_are_saved_with_their_own_hours_and_prerequisites()
    {
        AssertSaved(await LoadAsync(Level1, Programs, Demo));

        var plans = await ReadAsync(db => db.StudyPlans.Where(p => p.ProgramId != null).Include(p => p.Program)
            .Include(p => p.ElectiveGroups).Include(p => p.Courses).ThenInclude(c => c.Course)
            .Include(p => p.Courses).ThenInclude(c => c.Prerequisites).ThenInclude(p => p.PrerequisiteCourse)
            .AsSplitQuery().ToDictionaryAsync(p => p.Program!.Code, Token));

        Assert.Equal(28, plans.Count);
        Assert.All(plans.Values, plan =>
        {
            Assert.Equal(StudyPlanStatus.Active, plan.Status);
            Assert.Equal(108, plan.Courses.Where(c => c.IsRequired).Sum(c => c.CreditHours)
                + plan.ElectiveGroups.Sum(g => g.RequiredCredits));
        });

        // One course, two hours in chemistry (page 58) and three in chemistry with computer science (page 67).
        Assert.Equal(2, Find("ك", "ك 231").CreditHours);
        Assert.Equal(3, Find(@"ك\س", "ك 231").CreditHours);

        // One code, two courses (pages 105 and 123).
        Assert.NotEqual(Find("ب", "ج 221").CourseId, Find("جف", "ج 221").CourseId);

        Assert.Equal(["ر 212"], Find("س", "ر 311").Prerequisites.Select(p => p.PrerequisiteCourse.CourseCode));

        // Their prerequisites are in no plan of the student, so they are cancelled.
        Assert.Empty(Find("ج", "ج 412").Prerequisites);
        Assert.Null(Find("جف", "ج 411").UnknownPrerequisites);

        StudyPlanCourse Find(string program, string code) =>
            plans[program].Courses.Single(c => c.Course.CourseCode == code);
    }

    [Fact]
    public async Task Loading_the_programs_again_changes_nothing()
    {
        AssertSaved(await LoadAsync(Level1, Programs, Demo));

        var again = await LoadAsync(Level1, Programs);

        AssertSaved(again);
        Assert.All(again.Files, file => Assert.Equal((0, 0), (file.Added, file.Updated)));
    }
}
