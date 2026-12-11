namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProMissingMediaRootException(int pathId, int mediaId)
    : SmartCdCatalogProCorruptCatalogException($"Paths.IDPATH {pathId} belongs to missing media root {mediaId}");
