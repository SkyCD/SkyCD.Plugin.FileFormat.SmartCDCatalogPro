namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProCrossMediaPathException(int elementId)
    : SmartCdCatalogProCorruptCatalogException($"Elements.ID {elementId} links paths from different media roots");
