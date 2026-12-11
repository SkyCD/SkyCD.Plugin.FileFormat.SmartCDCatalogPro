using System;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProUnsupportedJetFormatException(Exception innerException)
    : SmartCdCatalogProInvalidFormatException("the database uses an unsupported Jet or encryption format", innerException);
