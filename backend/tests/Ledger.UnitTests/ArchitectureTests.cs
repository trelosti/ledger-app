using Ledger.Domain;

namespace Ledger.UnitTests;

public class ArchitectureTests
{
    [Fact]
    public void Domain_depends_only_on_the_base_class_library() =>
        Assert.All(
            typeof(LedgerAccount).Assembly.GetReferencedAssemblies(),
            assembly => Assert.StartsWith("System.", assembly.Name));
}
