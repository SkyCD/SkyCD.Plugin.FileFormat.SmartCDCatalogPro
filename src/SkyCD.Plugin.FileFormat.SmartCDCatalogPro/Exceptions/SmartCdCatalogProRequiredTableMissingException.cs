namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProRequiredTableMissingException(string table)
    : SmartCdCatalogProUnsupportedSchemaException($"the required {table} table is missing");
