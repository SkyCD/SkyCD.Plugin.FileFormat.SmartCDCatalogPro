using SkyCD.Testing;
using Xunit;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var metadata = PluginAssemblyMetadata.Inspect(System.Reflection.Assembly.Load("SkyCD.Plugin.FileFormat.SmartCDCatalogPro"));

        Assert.NotEmpty(metadata.CapabilityTypes);
    }
}
