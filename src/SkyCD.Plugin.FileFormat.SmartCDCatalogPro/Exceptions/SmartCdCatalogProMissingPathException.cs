namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProMissingPathException(int elementId, string column, int pathId)
    : SmartCdCatalogProCorruptCatalogException($"Elements.ID {elementId} references missing path {pathId} in {column}");
