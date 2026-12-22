using AcademicAdvising.Application.Common.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Application.Tests;

[Trait("Task", "T02.2")]
public class ArchitectureTests
{
    [Fact]
    public void The_application_layer_knows_no_database_and_no_web()
    {
        string[] allowed =
        [
            "AcademicAdvising.Domain",
            "FluentValidation",
            "FluentValidation.DependencyInjectionExtensions",
            "Microsoft.Extensions.DependencyInjection.Abstractions",
        ];

        Assert.All(typeof(IUnitOfWork).Assembly.GetReferencedAssemblies(), reference =>
            Assert.True(allowed.Contains(reference.Name) || reference.Name!.StartsWith("System."), reference.Name));
    }

    [Fact]
    public void Only_the_unit_of_work_can_save()
    {
        var saving = typeof(IUnitOfWork).Assembly.GetExportedTypes()
            .Where(type => type.IsInterface && type.GetMethods().Any(m => m.Name.StartsWith("Save")));

        Assert.Equal([typeof(IUnitOfWork)], saving);
    }

    [Fact]
    public void The_layer_registers_without_errors()
    {
        using var provider = new ServiceCollection().AddApplication()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.NotNull(provider);
    }
}
