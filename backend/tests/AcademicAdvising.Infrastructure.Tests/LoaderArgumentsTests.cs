using AcademicAdvising.DataLoader;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T04.1")]
public class LoaderArgumentsTests
{
    [Fact]
    public void All_options_are_read()
    {
        var options = LoaderArguments.Parse(["a", "--as", "admin@test.edu", "b", "--check", "--passwords", "p.csv"])!;

        Assert.Equal(["a", "b"], options.Folders);
        Assert.Equal(("admin@test.edu", true, "p.csv"), (options.AdminEmail, options.CheckOnly, options.PasswordsFile));
    }

    [Theory]
    [InlineData]
    [InlineData("--check")]
    [InlineData("a", "--chek")]
    [InlineData("a", "--as")]
    public void Anything_unclear_shows_the_usage(params string[] args) => Assert.Null(LoaderArguments.Parse(args));
}
