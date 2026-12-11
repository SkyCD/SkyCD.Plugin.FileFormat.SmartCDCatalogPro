using System.Linq;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;
using SkyCD.SDK.Localization;
using Xunit;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests;

public sealed class ExceptionCatalogTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("lt")]
    public void RegistersNativeAndReportImportErrorTranslations(string culture)
    {
        Assert.Single(typeof(SmartCdCatalogProPlugin).GetConstructors());
        var registry = new RecordingTranslationRegistry();
        _ = new SmartCdCatalogProPlugin(TestTemporaryFiles.Instance, registry);

        var catalog = Assert.IsType<EmbeddedTranslationCatalog>(registry.Catalog);
        var yaml = Assert.IsType<string>(catalog.GetCatalog(culture));
        var exceptionNamespace = typeof(SmartCdCatalogProInvalidCsvException).Namespace;
        var exceptionTypes = typeof(SmartCdCatalogProPlugin).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.Namespace == exceptionNamespace).ToArray();
        Assert.Contains(typeof(SmartCdCatalogProInvalidCsvException), exceptionTypes);
        Assert.Contains(typeof(SmartCdCatalogProInvalidJetHeaderException), exceptionTypes);
        Assert.All(exceptionTypes, type =>
        {
            var key = ExceptionTranslationKey.FromType(type);
            Assert.StartsWith("exceptions.sky_cd.plugin.file_format.smart_cd_catalog_pro.exceptions.", key);
            Assert.Contains($"            {key[(key.LastIndexOf('.') + 1)..]}: \"", yaml);
        });
    }
}
