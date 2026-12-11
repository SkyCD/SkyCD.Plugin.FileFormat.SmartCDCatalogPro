using System;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProRejectedPasswordException(Exception innerException)
    : SmartCdCatalogProInvalidFormatException("the fixed Jet database password was rejected", innerException);
