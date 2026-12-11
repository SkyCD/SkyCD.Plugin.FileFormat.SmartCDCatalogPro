using System;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProDamagedJetDatabaseException(Exception innerException)
    : SmartCdCatalogProCorruptCatalogException("the Jet header or catalog pages are damaged", innerException);
