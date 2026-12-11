using System;
using System.IO;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;

public sealed class SmartCdCatalogProInvalidCsvException(long line, Exception? innerException = null)
    : IOException($"Invalid Smart CD Catalog PRO CSV report at line {line}.", innerException);
