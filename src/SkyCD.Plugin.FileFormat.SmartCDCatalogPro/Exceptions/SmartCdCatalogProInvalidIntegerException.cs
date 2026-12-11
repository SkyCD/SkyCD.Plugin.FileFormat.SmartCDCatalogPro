namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProInvalidIntegerException(string table, string column)
    : SmartCdCatalogProCorruptCatalogException($"{table}.{column} contains a missing or non-integer value");
