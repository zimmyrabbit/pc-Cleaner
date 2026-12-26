using CleanSlate.Core.Capacity;

namespace CleanSlate.Core.Tests;

public class CapacityScannerTests
{
    [Fact]
    public void Scan_OnRealPc_DoesNotThrow_AndReturnsItems()
    {
        var items = new CapacityScanner().Scan();

        Assert.NotEmpty(items);
        Assert.All(items, item => Assert.True(item.SizeBytes >= 0));
    }
}
