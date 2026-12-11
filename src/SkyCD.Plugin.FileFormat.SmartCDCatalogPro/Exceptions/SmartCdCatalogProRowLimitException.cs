namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProRowLimitException(string table, int maxRows)
    : SmartCdCatalogProCorruptCatalogException($"the {table} table exceeds the supported {maxRows} row limit");
