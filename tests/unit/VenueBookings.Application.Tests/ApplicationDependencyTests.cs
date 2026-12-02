using System.Reflection;

namespace VenueBookings.Application.Tests;

public sealed class ApplicationDependencyTests
{
    [Fact]
    public void Application_depends_only_on_the_domain_and_the_base_class_library()
    {
        var references = Assembly.Load("VenueBookings.Application").GetReferencedAssemblies();

        Assert.All(references, reference => Assert.True(
            reference.Name == "VenueBookings.Domain" || reference.Name!.StartsWith("System", StringComparison.Ordinal),
            $"Application must not reference {reference.Name}."));
    }
}
