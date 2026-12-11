using System;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProReferencedTableMissingException(Exception innerException)
    : SmartCdCatalogProUnsupportedSchemaException("a referenced table is missing", innerException);
