namespace AcademicAdvising.SeedData.Tests;

[Trait("Gate", "T28")]
[Trait("Task", "T28.5")]
public sealed class CourseTests
{
    [Fact]
    public void Every_course_of_a_plan_exists() =>
        Assert.All(Curriculum.PlanCourses, c => Assert.True(Curriculum.ByKey.ContainsKey(c.Course), c.ToString()));

    [Fact]
    public void A_code_is_repeated_only_when_the_regulations_give_it_to_two_courses()
    {
        var plain = Curriculum.Courses.Where(c => c.Key == c.Code).Select(c => c.Code).ToList();
        var reused = Curriculum.Courses.Where(c => c.Key != c.Code).ToList();

        Assert.Equal(plain.Count, plain.Distinct().Count());
        Assert.All(reused, c =>
        {
            Assert.Contains(c.Code, plain);
            Assert.StartsWith($"{c.Code}@", c.Key);
            Assert.NotEqual(Curriculum.ByKey[c.Code].Title, c.Title);
        });
    }

    /// <summary>Art. 24: the letter is the department, the hundreds digit is the level, the last digit is the term.</summary>
    [Fact]
    public void Codes_follow_article_24() =>
        Assert.All(Curriculum.Courses, c =>
        {
            if (c.Scope == "University")
            {
                Assert.Matches("^ع [1-8]$", c.Code);
                Assert.Equal((1, null, ""), (c.Level, c.TermParity, c.Department));
                return;
            }

            Assert.Matches("^[رفكنحج] [1-4][0-9]{2}$", c.Code);
            Assert.Equal(c.Level == 1 ? "College" : "Department", c.Scope);
            Assert.Equal((c.Code[..1], c.Code[2] - '0', (c.Code[^1] - '0') % 2 == 1 ? 1 : 2),
                (c.Department, c.Level, c.TermParity));
        });

    /// <summary>A recommended term that differs from the code would show a misread digit.</summary>
    [Fact]
    public void Plans_place_courses_in_the_level_and_term_of_their_code()
    {
        var misplaced = Curriculum.PlanCourses.Where(c => c.Level is not null).Where(c =>
            (Curriculum.ByKey[c.Course].Level, Curriculum.ByKey[c.Course].TermParity) != (c.Level!.Value, c.Term));

        // Printed that way on pages 51, 84 and 122.
        string[] expected = [@"ف\ك ف 401", "تح ك 414", "ج ج 215"];
        Assert.Equal(expected.Order(), misplaced.Select(c => $"{c.Plan} {c.Course}").Order());
    }

    [Fact]
    public void Prerequisites_come_in_an_earlier_term_and_so_have_no_cycle()
    {
        foreach (var plan in Curriculum.Plans)
        {
            var terms = Curriculum.Of(plan.Code).Where(c => c.Level is not null)
                .ToDictionary(c => Curriculum.ByKey[c.Course].Code, c => (c.Level!.Value, c.Term!.Value));
            foreach (var course in Curriculum.Of(plan.Code))
                foreach (var code in Curriculum.Parse(course.Prerequisites).SelectMany(any => any))
                    if (terms.TryGetValue(code, out var term))
                        Assert.True(term.CompareTo((course.Level!.Value, course.Term!.Value)) < 0,
                            $"{plan.Code}: {code} is not before {course.Course}.");
        }
    }

    [Fact]
    public void Department_tables_have_no_prerequisite_cycle()
    {
        var done = new HashSet<string>();
        foreach (var course in Curriculum.Courses)
            Visit(course.Key, []);

        void Visit(string key, HashSet<string> path)
        {
            if (done.Contains(key) || !Curriculum.ByKey.TryGetValue(key, out var course))
                return;
            Assert.True(path.Add(key), $"{key} requires itself.");
            foreach (var code in Curriculum.Parse(course.Prerequisites).SelectMany(any => any))
                Visit(code, path);
            path.Remove(key);
            done.Add(key);
        }
    }

    /// <summary>
    /// Every contradiction inside the regulations is listed, and nothing else is. A typing mistake in the data
    /// shows up here as an issue that the file does not have.
    /// </summary>
    [Fact]
    public void Known_issues_are_exactly_the_contradictions_in_the_data() =>
        Assert.Equal(Issues().Distinct().Order(StringComparer.Ordinal),
            Curriculum.KnownIssues.Order(StringComparer.Ordinal));

    private static IEnumerable<string> Issues()
    {
        foreach (var c in Curriculum.Courses)
        {
            if (c.Key != c.Code)
                yield return $"CODE_REUSED,,{c.Key},{Curriculum.ByKey[c.Code].Title}";
            else if (!c.InDepartmentTable && c.Scope != "University")
                yield return $"NOT_IN_DEPARTMENT_TABLE,,{c.Key},";
            foreach (var code in Curriculum.Parse(c.Prerequisites).SelectMany(any => any))
                if (!Curriculum.ByKey.ContainsKey(code))
                    yield return $"PREREQUISITE_UNKNOWN,,{c.Key},{code}";

            // Art. 7: an hour of lectures is one credit, and one practical or training period is one credit.
            if (c.Lecture is { } lecture && lecture + (c.Practical > 0 || c.Training > 0 ? 1 : 0) != c.Credits)
                yield return $"HOURS_AGAINST_ARTICLE_7,,{c.Key},{lecture}+{c.Practical}+{c.Training}={c.Credits}";
        }

        foreach (var c in Curriculum.PlanCourses)
        {
            var course = Curriculum.ByKey[c.Course];
            var printed = Curriculum.Parse(c.Prerequisites);
            if (c.Credits != course.Credits)
                yield return $"CREDITS_DIFFER,{c.Plan},{c.Course},{c.Credits}<>{course.Credits}";
            if (course.InDepartmentTable && !SamePrerequisites(printed, Curriculum.Parse(course.Prerequisites)))
                yield return $"PREREQUISITES_DIFFER,{c.Plan},{c.Course},{c.Prerequisites}<>{course.Prerequisites}";

            foreach (var code in printed.SelectMany(any => any).Where(code => !Curriculum.ByKey.ContainsKey(code)))
                yield return $"PREREQUISITE_UNKNOWN,{c.Plan},{c.Course},{code}";
        }

        foreach (var (division, program) in Curriculum.Paths)
        {
            var available = Curriculum.Of(division).Concat(Curriculum.Of(program))
                .ToDictionary(c => Curriculum.ByKey[c.Course].Code);
            foreach (var c in Curriculum.Of(program))
                foreach (var any in Curriculum.Parse(c.Prerequisites))
                {
                    var found = any.Where(available.ContainsKey).ToList();
                    if (found.Count == 0 && any.Any(Curriculum.ByKey.ContainsKey))
                        yield return $"PREREQUISITE_NOT_IN_PLAN,{program},{c.Course},{string.Join('|', any)}";
                    else if (found.Count > 0 && c.Group == "" && found.All(code => available[code].Group != ""))
                        yield return $"PREREQUISITE_IS_ELECTIVE,{program},{c.Course},{string.Join('|', found)}";
                }
        }
    }

    /// <summary>A plan may print the one alternative that its students have studied.</summary>
    private static bool SamePrerequisites(string[][] plan, string[][] table) =>
        plan.Length == table.Length && table.All(any => plan.Any(p => p.All(any.Contains)));
}
