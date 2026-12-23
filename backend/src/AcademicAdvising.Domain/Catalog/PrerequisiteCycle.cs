namespace AcademicAdvising.Domain.Catalog;

/// <summary>A circle of prerequisites would make all its courses impossible to register.</summary>
public static class PrerequisiteCycle
{
    /// <summary>The course codes of one circle, or null when there is none.</summary>
    public static IReadOnlyList<string>? Find(IEnumerable<(string Course, string Requires)> prerequisites)
    {
        var requires = prerequisites.ToLookup(p => p.Course, p => p.Requires);
        var finished = new HashSet<string>();
        var path = new List<string>();
        return requires.Select(course => Visit(course.Key)).FirstOrDefault(cycle => cycle is not null);

        IReadOnlyList<string>? Visit(string course)
        {
            if (path.IndexOf(course) is var start and >= 0)
            {
                return [.. path[start..], course];
            }

            if (finished.Contains(course))
            {
                return null;
            }

            path.Add(course);
            foreach (var next in requires[course])
            {
                if (Visit(next) is { } cycle)
                {
                    return cycle;
                }
            }

            path.RemoveAt(path.Count - 1);
            finished.Add(course);
            return null;
        }
    }
}
