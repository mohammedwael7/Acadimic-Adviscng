using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;

namespace AcademicAdvising.SeedData.Tests;

/// <summary>Expected values are typed here from the table headings of the 2015 regulations, not read from the files.</summary>
[Trait("Gate", "T28")]
public sealed class PlanTests
{
    /// <summary>
    /// Required and elective credits of each term, from Level 2 term 1 to Level 4 term 2, as the heading above
    /// each table prints them. Tasks: T28.2 computer science, T28.3 single programs, T28.4 double programs.
    /// </summary>
    public static IEnumerable<TheoryDataRow<string, string>> TermCredits()
    {
        (string Program, string Terms)[] headings =
        [
            ("ر", "18 15+3 15+3 15+3 15+3 15+3"),
            ("س", "18 15+3 15+3 15+3 16+2 15+3"),
            (@"ر\ص", "15+3 15+3 15+3 15+3 15+3 15+3"),
            (@"ر\س", "15+3 15+3 15+3 15+3 16+2 15+3"),
            (@"ر\ف", "18 18 15+3 15+3 19 14+3"),
            ("ف", "18 18 18 15+3 15+3 15+3"),
            (@"ف\فح", "15+3 15+3 18 15+3 18 15+3"),
            (@"ف\س", "18 18 15+3 15+3 15+3 15+3"),
            (@"ف\ك", "19 17 17+2 14+3 16+2 15+3"),
            ("ك", "18 18 18 18 17+2 13+4"),
            ("كح", "19 17 18 18 15+4 13+4"),
            (@"ك\كح", "19 17 19 17 16+2 16+2"),
            (@"ك\س", "15+3 18 15+3 15+3 15+3 16+2"),
            ("ن", "16+3 17 15+3 17+2 18 15+2"),
            ("م", "16+3 15+3 15+3 15+3 16+2 15+2"),
            ("تح", "18 18 15+3 16+2 15+2 17+2"),
            (@"ن\ك", "16+3 14+3 19 15+3 15+2 18"),
            (@"م\ك", "16+3 18 15+3 14+3 16+2 16+2"),
            ("ح", "19 17 15+3 15+3 15+3 16+2"),
            ("ش", "19 17 15+3 15+3 15+3 16+2"),
            ("أم", "19 17 15+3 15+3 16+2 16+2"),
            ("ب", "18 18 18 18 18 15+3"),
            (@"ح\ك", "19 17 17+2 14+3 16+2 16+2"),
            (@"ش\ك", "19 17 17+2 14+3 16+2 16+2"),
            ("ج", "18 18 15+3 15+3 15+3 15+3"),
            ("جف", "18 18 15+3 15+3 16+2 16+2"),
            ("بم", "18 18 15+3 15+3 16+2 16+2"),
            (@"ج\ك", "18 15+3 18 15+3 16+2 16+2"),
        ];
        return headings.Select(h => new TheoryDataRow<string, string>(h.Program, h.Terms)
            .WithTrait("Task", h.Program == "س" ? "T28.2" : h.Program.Contains('\\') ? "T28.4" : "T28.3"));
    }

    [Theory]
    [MemberData(nameof(TermCredits))]
    public void Program_terms_have_the_credits_of_their_heading(string program, string terms)
    {
        var courses = Curriculum.Of(program).ToList();
        var actual =
            from level in Enumerable.Range(2, 3)
            from term in Enumerable.Range(1, 2)
            let required = courses.Where(c => (c.Level, c.Term) == (level, term) && c.Group == "").Sum(c => c.Credits)
            let elective = Curriculum.Groups.Where(g => g.Plan == program && (g.Level, g.Term) == (level, term))
                .Sum(g => g.Credits)
            select elective == 0 ? $"{required}" : $"{required}+{elective}";

        Assert.Equal(terms, string.Join(' ', actual));
    }

    [Theory]
    [MemberData(nameof(TermCredits))]
    public void Program_has_108_credits(string program, string terms)
    {
        Assert.Equal(108, terms.Split(' ', '+').Sum(int.Parse));
        Assert.Equal(108, CreditsToEarn(program));
        Assert.Equal(108, Curriculum.Plans.Single(p => p.Program == program).OwnCredits);
    }

    [Theory]
    [MemberData(nameof(TermCredits))]
    public void Program_has_one_research_in_each_term_of_level_4(string program, string terms)
    {
        Assert.NotEmpty(terms);
        Assert.Equal([(4, 1, 1), (4, 2, 1)], Curriculum.Of(program).Where(c => c.Category == "GRADPROJ")
            .Select(c => (c.Level!.Value, c.Term!.Value, c.Credits)).Order());
    }

    [Theory]
    [Trait("Task", "T28.1")]
    [InlineData("MATH", "ر 101,ر 103,ف 101,ف 103,ك 101", "ر 102,ر 104,ف 104,ف 106,ك 102")]
    [InlineData("SCI", "ك 101,ن 101,ح 101,ج 101,ر 105", "ك 102,ن 102,ح 102,ج 102,ف 102")]
    public void Level_1_has_the_30_college_credits_of_its_division(string division, string first, string second)
    {
        var college = Curriculum.Of(division).Where(c => c.Category == "COLL").ToList();

        Assert.All(college, c => Assert.Equal((1, 3, ""), (c.Level, c.Credits, c.Group)));
        Assert.Equal(first.Split(',').Order(), college.Where(c => c.Term == 1).Select(c => c.Course).Order());
        Assert.Equal(second.Split(',').Order(), college.Where(c => c.Term == 2).Select(c => c.Course).Order());
    }

    [Theory]
    [Trait("Task", "T28.1")]
    [InlineData("MATH")]
    [InlineData("SCI")]
    public void Level_1_has_the_8_university_credits(string division)
    {
        var university = Curriculum.Of(division).Where(c => c.Category == "UNIV").ToList();
        var group = Assert.Single(Curriculum.Groups, g => g.Plan == division);

        Assert.All(university, c => Assert.Equal((null, null, 2), (c.Level, c.Term, c.Credits)));
        Assert.Equal(["ع 1", "ع 2"], university.Where(c => c.Group == "").Select(c => c.Course).Order());
        Assert.Equal(["ع 3", "ع 4", "ع 5", "ع 6", "ع 7", "ع 8"],
            university.Where(c => c.Group == group.Key).Select(c => c.Course).Order());
        Assert.Equal((4, 2), (group.Credits, group.Courses));
    }

    [Fact]
    public void There_are_30_plans() =>
        Assert.Equal(Curriculum.Paths.Select(p => p.Program).Distinct().Concat(["MATH", "SCI"]).Order(),
            Curriculum.Plans.Select(p => p.Code).Order());

    [Fact]
    public void Each_division_and_program_together_have_146_credits() =>
        Assert.All(Curriculum.Paths, p => Assert.Equal(146, CreditsToEarn(p.Division) + CreditsToEarn(p.Program)));

    /// <summary>Art. 9: 54 credits for each branch. Only the double programs whose elective groups have one branch.</summary>
    [Theory]
    [Trait("Task", "T28.4")]
    [InlineData(@"ر\ف")]
    [InlineData(@"ف\س")]
    [InlineData(@"ف\ك")]
    [InlineData(@"ك\س")]
    [InlineData(@"ج\ك")]
    public void Double_program_has_54_credits_in_each_branch(string program)
    {
        var courses = Curriculum.Of(program).ToList();
        var branches = courses.Where(c => c.Group == "").Select(c => (Branch: c.Course[0], c.Credits))
            .Concat(Curriculum.Groups.Where(g => g.Plan == program).Select(g =>
                (Branch: Assert.Single(courses.Where(c => c.Group == g.Key).Select(c => c.Course[0]).Distinct()), g.Credits)))
            .GroupBy(c => c.Branch, c => c.Credits);

        Assert.Equal([54, 54], branches.Select(b => b.Sum()));
    }

    [Fact]
    public void Requirements_match_the_courses_of_each_category() =>
        Assert.All(Curriculum.Plans, plan => Assert.Equal(
            Curriculum.Of(plan.Code).GroupBy(c => c.Category)
                .Select(g => new RequirementRow(plan.Code, g.Key, CreditsToEarn(plan.Code, g.Key)))
                .OrderBy(r => r.Category, StringComparer.Ordinal),
            Curriculum.Requirements.Where(r => r.Plan == plan.Code)
                .OrderBy(r => r.Category, StringComparer.Ordinal)));

    [Fact]
    public void Each_elective_group_offers_a_choice_that_gives_exactly_its_credits() =>
        Assert.All(Curriculum.Groups, group =>
        {
            var options = Curriculum.Of(group.Plan).Where(c => c.Group == group.Key).ToList();
            Assert.True(options.Count > group.Courses, $"{group} has no choice.");
            Assert.All(options, o => Assert.Equal((group.Level, group.Term), (o.Level, o.Term)));
            Assert.All(options, o => Assert.Equal(group.Credits, o.Credits * group.Courses));
        });

    [Fact]
    public void No_course_is_repeated_in_a_plan() =>
        Assert.All(Curriculum.Plans, plan => Assert.Equal(
            Curriculum.Of(plan.Code).Count(),
            Curriculum.Of(plan.Code).Select(c => Curriculum.ByKey[c.Course].Code).Distinct().Count()));

    [Fact]
    public void The_domain_accepts_every_plan()
    {
        string[] categories = ["UNIV", "COLL", "MAJOR", "ELECT", "GRADPROJ"];
        var ids = Curriculum.Courses.Select((c, index) => (c.Key, Id: index + 1)).ToDictionary(c => c.Key, c => c.Id);

        Assert.All(Curriculum.Plans, row =>
        {
            var plan = row.Program == ""
                ? StudyPlan.ForDivision(1, row.Name, 1, 1, (short)row.TotalCredits)
                : StudyPlan.ForProgram(1, row.Name, 1, 1, (short)row.TotalCredits);
            var groups = Curriculum.Groups.Where(g => g.Plan == row.Code).ToDictionary(
                g => g.Key, g => plan.AddElectiveGroup(g.Key, (byte)g.Credits, (byte)g.Courses));
            foreach (var c in Curriculum.Of(row.Code))
            {
                var category = Array.IndexOf(categories, c.Category) + 1;
                Assert.NotEqual(0, category);
                if (c.Group == "")
                    plan.AddRequiredCourse(ids[c.Course], category, (byte)c.Credits, (byte?)c.Level, (byte?)c.Term);
                else
                    plan.AddElectiveCourse(
                        ids[c.Course], category, groups[c.Group], (byte)c.Credits, (byte?)c.Level, (byte?)c.Term);
            }

            plan.Activate();
            Assert.Equal(Curriculum.Of(row.Code).Count(), plan.Courses.Count);
        });
    }

    [Fact]
    public void The_domain_accepts_every_course()
    {
        string[] departments = ["ر", "ف", "ك", "ن", "ح", "ج"];
        Assert.All(Curriculum.Courses, c => _ = new Course(
            c.Code, c.Title, (byte)c.Credits, Enum.Parse<CourseScope>(c.Scope), (byte)c.Level,
            c.Department == "" ? null : Array.IndexOf(departments, c.Department) + 1,
            (byte)(c.Lecture ?? 0), (byte)(c.Practical ?? 0), (byte?)c.TermParity,
            codeVariant: c.Key == c.Code ? null : c.Key[(c.Code.Length + 1)..]));
    }

    /// <summary>The same check that the data loader runs before it activates a plan (T04).</summary>
    [Fact]
    public void The_loader_check_finds_no_problem_in_any_plan() =>
        Assert.All(Curriculum.Plans, plan =>
        {
            var courses = Curriculum.Of(plan.Code).ToList();
            var content = new PlanContent(
                courses.ConvertAll(c => new PlannedCourse(c.Course, (byte)c.Credits, c.Category, (byte?)c.Level,
                    (byte?)c.Term, c.Group == "" ? null : c.Group)),
                [.. Curriculum.Groups.Where(g => g.Plan == plan.Code)
                    .Select(g => new PlannedGroup(g.Key, (byte)g.Credits, (byte?)g.Courses))],
                Curriculum.Requirements.Where(r => r.Plan == plan.Code).ToDictionary(r => r.Category, r => r.Credits),
                plan.OwnCredits,
                [.. courses.SelectMany(c => Curriculum.Parse(c.Prerequisites).Select(any => new PlannedPrerequisite(c.Course, any)))]);

            Assert.Empty(PlanCheck.Problems(content, plan.Program == "" ? 38 : 108, 19));
        });

    /// <summary>The two folders were typed from the regulations separately, so a difference is a mistake in one.</summary>
    [Fact]
    [Trait("Task", "T28.1")]
    public void Level_1_equals_the_files_that_the_loader_reads()
    {
        var plans = Curriculum.Loaded("level1", "plan-courses.csv")
            .Select(c => (c["Owner"], c["CourseCode"], c["Category"], c["Level"], c["Term"], c["Group"] != ""));
        Assert.Equal(plans.Order(), Curriculum.PlanCourses.Where(c => c.Plan is "MATH" or "SCI")
            .Select(c => (c.Plan, c.Course, c.Category, $"{c.Level}", $"{c.Term}", c.Group != "")).Order());

        // The loader files write 0 where the regulations print no hours, which is only the university courses.
        var courses = Curriculum.Loaded("level1", "courses.csv").Select(c =>
            (c["CourseCode"], c["TitleAr"], c["CreditHours"], c["DepartmentCode"], c["LectureHours"], c["PracticalHours"]));
        Assert.Equal(courses.Order(), Curriculum.Courses.Where(c => c.Level == 1).Select(c =>
            (c.Code, c.Title, $"{c.Credits}", c.Department, $"{c.Lecture ?? 0}", $"{c.Practical ?? 0}")).Order());
    }

    private static int CreditsToEarn(string plan, string? category = null)
    {
        var courses = Curriculum.Of(plan).Where(c => category is null || c.Category == category).ToList();
        return courses.Where(c => c.Group == "").Sum(c => c.Credits)
            + courses.Select(c => c.Group).Where(g => g != "").Distinct()
                .Sum(key => Curriculum.Groups.Single(g => (g.Plan, g.Key) == (plan, key)).Credits);
    }
}
