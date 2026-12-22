using AcademicAdvising.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.IntegrationTests;

[Trait("Task", "T02.2")]
public class ArchitectureTests
{
    private static readonly Type[] Controllers =
        [.. typeof(Program).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(ControllerBase)) && !t.IsAbstract)];

    [Fact]
    public void Every_controller_uses_the_common_base() =>
        Assert.All(Controllers, c => Assert.True(c.IsSubclassOf(typeof(ApiControllerBase)), c.Name));

    [Fact]
    public void No_controller_takes_a_database_or_repository_type()
    {
        var taken =
            from controller in Controllers
            from parameters in controller.GetConstructors().Select(c => c.GetParameters())
                .Concat(controller.GetMethods().Select(m => m.GetParameters()))
            from parameter in parameters
            where parameter.ParameterType.Namespace is { } name
                && (name.StartsWith("AcademicAdvising.Infrastructure") || name.EndsWith(".Persistence"))
            select $"{controller.Name}: {parameter.ParameterType.Name}";

        Assert.Empty(taken);
    }
}
