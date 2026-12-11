namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProDuplicateIdException(string table, string column, int id)
    : SmartCdCatalogProCorruptCatalogException($"duplicate {table}.{column} value {id}");
