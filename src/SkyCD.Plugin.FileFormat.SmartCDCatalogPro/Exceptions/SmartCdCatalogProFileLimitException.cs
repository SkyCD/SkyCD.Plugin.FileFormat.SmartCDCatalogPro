namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProFileLimitException(long maxBytes)
    : SmartCdCatalogProInvalidFormatException($"the database exceeds the supported {maxBytes} byte limit");
