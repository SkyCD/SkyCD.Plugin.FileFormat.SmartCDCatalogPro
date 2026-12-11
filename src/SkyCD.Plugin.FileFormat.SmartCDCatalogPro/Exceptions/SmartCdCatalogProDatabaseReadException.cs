using System;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProDatabaseReadException(Exception innerException)
    : SmartCdCatalogProCorruptCatalogException("the database could not be read", innerException);
