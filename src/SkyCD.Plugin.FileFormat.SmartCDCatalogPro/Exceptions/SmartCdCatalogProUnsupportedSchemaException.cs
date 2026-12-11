using System;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public abstract class SmartCdCatalogProUnsupportedSchemaException : InvalidOperationException
{
    protected SmartCdCatalogProUnsupportedSchemaException(string reason, Exception? innerException = null)
        : base($"Unsupported Smart CD Catalog PRO catalog schema: {reason}", innerException)
    {
    }
}
