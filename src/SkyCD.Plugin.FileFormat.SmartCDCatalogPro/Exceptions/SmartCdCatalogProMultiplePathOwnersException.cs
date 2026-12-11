namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProMultiplePathOwnersException(int pathId)
    : SmartCdCatalogProCorruptCatalogException($"path {pathId} is claimed by more than one folder");
