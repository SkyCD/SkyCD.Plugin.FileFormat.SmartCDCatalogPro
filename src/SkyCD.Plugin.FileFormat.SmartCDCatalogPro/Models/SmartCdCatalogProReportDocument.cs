using System.Collections;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Models;

/// <summary>
/// Structured document representing a Smart CD Catalog PRO import. Node rows use the
/// shared flat contract
/// (<c>nodeId</c>/<c>parentId</c>/<c>kind</c>/<c>name</c>/<c>sizeBytes</c>/<c>properties</c>).
/// </summary>
public sealed class SmartCdCatalogProReportDocument : IReadOnlyList<CatalogItem>
{
    private readonly IReadOnlyList<CatalogItem> rows;

    public SmartCdCatalogProReportDocument(
        IReadOnlyList<CatalogItem> rows,
        SmartCdCatalogProImportSummary summary)
    {
        this.rows = rows;
        Summary = summary;
    }

    public SmartCdCatalogProImportSummary Summary { get; }

    public IReadOnlyList<CatalogItem> Rows => rows;

    public int Count => rows.Count;

    public CatalogItem this[int index] => rows[index];

    public IEnumerator<CatalogItem> GetEnumerator() => rows.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => rows.GetEnumerator();
}
