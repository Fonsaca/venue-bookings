using VenueBookings.Domain;

namespace VenueBookings.Domain.Tests;

public sealed class DomainDependencyTests
{
    [Fact]
    public void Domain_depends_only_on_the_base_class_library()
    {
        var references = typeof(VenueClock).Assembly.GetReferencedAssemblies();

        Assert.All(references, reference => Assert.StartsWith("System", reference.Name, StringComparison.Ordinal));
    }
}
