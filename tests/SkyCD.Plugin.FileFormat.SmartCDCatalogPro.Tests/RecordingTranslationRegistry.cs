using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests;

internal sealed class RecordingTranslationRegistry : ITranslationRegistry
{
    public EmbeddedTranslationCatalog? Catalog { get; private set; }

    public void RegisterCatalog(EmbeddedTranslationCatalog catalog) => Catalog = catalog;
}
