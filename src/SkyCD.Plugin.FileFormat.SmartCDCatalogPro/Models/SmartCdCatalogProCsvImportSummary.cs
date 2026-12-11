namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Models;

public sealed record SmartCdCatalogProCsvImportSummary(
    int DiskCount, int ReportRows, int ImportedRows, int CensoredRows, int SkippedRows);
