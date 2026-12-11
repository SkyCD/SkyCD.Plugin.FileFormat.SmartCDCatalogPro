namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProFileOwnsFolderPathException(int elementId)
    : SmartCdCatalogProCorruptCatalogException($"Elements.ID {elementId} is a file but declares a child path");
