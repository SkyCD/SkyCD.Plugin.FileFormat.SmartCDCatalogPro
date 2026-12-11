using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Services;
using SkyCD.SDK.Localization;
using Xunit;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var assembly = System.Reflection.Assembly.Load("SkyCD.Plugin.FileFormat.SmartCDCatalogPro");

        Assert.Contains(assembly.GetExportedTypes(), type =>
            !type.IsAbstract && type.IsAssignableTo(typeof(IPluginCapability)) &&
            type.GetConstructor([typeof(IPluginTemporaryFileService), typeof(ITranslationRegistry)]) is not null);
    }
}
