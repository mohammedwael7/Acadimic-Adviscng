using AcademicAdvising.Application.Students;
using AcademicAdvising.Domain.AcademicCalendar;

namespace AcademicAdvising.Application.Tests.Students;

[Trait("Task", "T07.3")]
[Trait("Gate", "T07")]
public sealed class ResultVisibilityTests
{
    private const int Semester = 5, Program = 2;

    private static GradePublication Row(int? program, bool published, ResultType type = ResultType.Final)
    {
        var row = new GradePublication(Semester, type, program);
        if (published)
        {
            row.Publish(1, new DateTime(2026, 9, 20, 0, 0, 0, DateTimeKind.Utc));
        }

        return row;
    }

    private static bool Final(int? program, params GradePublication[] rows) =>
        new ResultVisibility(rows, program).IsPublished(Semester, ResultType.Final);

    [Fact]
    public void Without_a_publication_a_result_is_hidden()
    {
        Assert.False(Final(Program));
        Assert.False(Final(Program, Row(null, published: false)));
    }

    [Fact]
    public void A_publication_covers_its_own_semester_and_type_only()
    {
        var visibility = new ResultVisibility([Row(null, published: true)], Program);

        Assert.True(visibility.IsPublished(Semester, ResultType.Final));
        Assert.False(visibility.IsPublished(Semester, ResultType.CumulativeGpa));
        Assert.False(visibility.IsPublished(Semester + 1, ResultType.Final));
    }

    [Fact]
    public void The_row_of_the_program_wins_over_the_row_of_every_program_in_any_order()
    {
        Assert.False(Final(Program, Row(null, published: true), Row(Program, published: false)));
        Assert.False(Final(Program, Row(Program, published: false), Row(null, published: true)));
        Assert.True(Final(Program, Row(null, published: false), Row(Program, published: true)));
    }

    [Fact]
    public void The_row_of_another_program_says_nothing()
    {
        Assert.False(Final(Program, Row(3, published: true)));
        Assert.False(Final(null, Row(3, published: true)));
    }
}
