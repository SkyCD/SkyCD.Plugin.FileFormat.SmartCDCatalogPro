using System.Collections.Generic;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Models;

internal sealed record SmartCdCatalogProCsvDisk(
    Dictionary<string, string> Metadata,
    List<SmartCdCatalogProCsvRow> Rows);
