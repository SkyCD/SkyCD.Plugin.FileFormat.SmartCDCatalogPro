using System.Collections;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Models;

/// <summary>
/// Structured document representing a Smart CD Catalog PRO import. Node rows use the
/// shared flat contract
/// (<c>nodeId</c>/<c>parentId</c>/<c>kind</c>/<c>name</c>/<c>sizeBytes</c>/<c>properties</c>).
/// </summary>
public sealed class SmartCdCatalogProReportDocument : IReadOnlyList<CatalogRecord>
{
    private readonly IReadOnlyList<CatalogRecord> rows;

    public SmartCdCatalogProReportDocument(
        IReadOnlyList<CatalogRecord> rows,
        SmartCdCatalogProImportSummary summary)
    {
        this.rows = rows;
        Summary = summary;
    }

    public SmartCdCatalogProImportSummary Summary { get; }

    public IReadOnlyList<CatalogRecord> Rows => rows;

    public int Count => rows.Count;

    public CatalogRecord this[int index] => rows[index];

    public IEnumerator<CatalogRecord> GetEnumerator() => rows.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => rows.GetEnumerator();
}
