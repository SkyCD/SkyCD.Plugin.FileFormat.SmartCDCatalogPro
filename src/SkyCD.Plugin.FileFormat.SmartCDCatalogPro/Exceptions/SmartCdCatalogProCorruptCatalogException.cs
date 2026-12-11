using System;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public abstract class SmartCdCatalogProCorruptCatalogException : InvalidOperationException
{
    protected SmartCdCatalogProCorruptCatalogException(string reason, Exception? innerException = null)
        : base($"Corrupt Smart CD Catalog PRO catalog: {reason}", innerException)
    {
    }
}
