using AcademicAdvising.Domain.AcademicCalendar;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T12.2")]
[Trait("Gate", "T12")]
public class PublicationPolicyTests
{
    private static GradePublication Row(ResultType type, bool published = true, int? program = null)
    {
        var row = new GradePublication(1, type, program);
        if (published)
        {
            row.Publish(1, Now);
        }

        return row;
    }

    [Fact]
    public void Nothing_and_the_final_results_alone_are_fine()
    {
        Assert.False(PublicationPolicy.RevealsHiddenResults([]));
        Assert.False(PublicationPolicy.RevealsHiddenResults([Row(ResultType.Final)]));
    }

    [Theory]
    [InlineData(ResultType.SemesterGpa)]
    [InlineData(ResultType.CumulativeGpa)]
    public void An_average_needs_the_final_results(ResultType average)
    {
        Assert.True(PublicationPolicy.RevealsHiddenResults([Row(average)]));
        Assert.True(PublicationPolicy.RevealsHiddenResults([Row(average), Row(ResultType.Final, published: false)]));
        Assert.False(PublicationPolicy.RevealsHiddenResults([Row(average), Row(ResultType.Final)]));
    }

    [Fact]
    public void Every_program_is_checked_with_its_own_rows_first()
    {
        // The averages are out for everybody, and program 3 keeps its results back.
        Assert.True(PublicationPolicy.RevealsHiddenResults(
            [Row(ResultType.Final), Row(ResultType.CumulativeGpa), Row(ResultType.Final, published: false, program: 3)]));
        Assert.False(PublicationPolicy.RevealsHiddenResults(
        [
            Row(ResultType.Final), Row(ResultType.CumulativeGpa), Row(ResultType.Final, published: false, program: 3),
            Row(ResultType.CumulativeGpa, published: false, program: 3),
        ]));

        // Results published for program 3 only do not open the averages for the others.
        Assert.True(PublicationPolicy.RevealsHiddenResults(
            [Row(ResultType.Final, program: 3), Row(ResultType.CumulativeGpa)]));
        Assert.False(PublicationPolicy.RevealsHiddenResults(
            [Row(ResultType.Final), Row(ResultType.CumulativeGpa, program: 3)]));
    }
}
