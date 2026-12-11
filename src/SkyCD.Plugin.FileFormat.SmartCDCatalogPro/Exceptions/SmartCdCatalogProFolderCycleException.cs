namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProFolderCycleException(int elementId)
    : SmartCdCatalogProCorruptCatalogException($"folder/path hierarchy contains a cycle at Elements.ID {elementId}");
