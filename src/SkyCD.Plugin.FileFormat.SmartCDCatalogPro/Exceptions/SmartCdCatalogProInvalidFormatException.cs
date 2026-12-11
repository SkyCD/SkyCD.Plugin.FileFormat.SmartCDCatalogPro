using System;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public abstract class SmartCdCatalogProInvalidFormatException : InvalidOperationException
{
    protected SmartCdCatalogProInvalidFormatException(string reason, Exception? innerException = null)
        : base($"Not a Smart CD Catalog PRO .scdc catalog: {reason}", innerException)
    {
    }
}
