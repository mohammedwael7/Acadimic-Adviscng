using AcademicAdvising.Domain.Identity;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T02.2")]
public class ArchitectureTests
{
    [Fact]
    public void The_domain_depends_on_nothing_but_dotnet() => Assert.All(
        typeof(User).Assembly.GetReferencedAssemblies(),
        reference => Assert.StartsWith("System.", reference.Name));

    [Fact]
    public void No_entity_can_be_changed_from_outside()
    {
        var writable = typeof(User).Assembly.GetExportedTypes()
            .Where(type => type.IsClass && !type.IsAssignableTo(typeof(Exception)) && !IsRecord(type))
            .SelectMany(type => type.GetProperties())
            .Where(property => property.SetMethod is { IsPublic: true })
            .Select(property => $"{property.DeclaringType!.Name}.{property.Name}");

        Assert.Empty(writable);
    }

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null;
}
