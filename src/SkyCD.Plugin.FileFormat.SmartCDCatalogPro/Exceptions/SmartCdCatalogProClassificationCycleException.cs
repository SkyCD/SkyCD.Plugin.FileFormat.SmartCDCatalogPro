namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProClassificationCycleException(int id)
    : SmartCdCatalogProCorruptCatalogException($"classification hierarchy contains a cycle at ID {id}");
