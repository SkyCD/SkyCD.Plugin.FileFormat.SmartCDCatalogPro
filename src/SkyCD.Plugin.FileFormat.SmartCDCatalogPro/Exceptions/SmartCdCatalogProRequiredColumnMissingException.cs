namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProRequiredColumnMissingException(string table, string column)
    : SmartCdCatalogProUnsupportedSchemaException($"the required {table}.{column} column is missing");
