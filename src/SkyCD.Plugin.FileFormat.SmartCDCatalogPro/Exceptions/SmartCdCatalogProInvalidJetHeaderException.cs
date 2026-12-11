namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProInvalidJetHeaderException()
    : SmartCdCatalogProInvalidFormatException("the file does not start with the Jet 4 database signature");
