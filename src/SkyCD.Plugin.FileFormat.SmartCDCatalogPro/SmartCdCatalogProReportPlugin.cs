using System;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Import;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Parsing;

using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Detection;
using SkyCD.SDK.FileFormats.Reading;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro;

public sealed class SmartCdCatalogProReportPlugin : IFileReaderCapability, IContentAwareFileFormatCapability
{
    public FileFormatDescriptor SupportedFormat => new(
        FormatId: "smart-cd-catalog-pro-csv",
        DisplayName: "Smart CD Catalog PRO Report (*.csv)",
        Extensions: [".csv"],
        MimeTypes: ["text/csv"],
        CanRead: true,
        CanWrite: false);

    public bool CanHandleContent(Stream stream, string? fileName = null)
    {
        if (!stream.CanRead)
        {
            return false;
        }

        var initialPosition = stream.CanSeek ? stream.Position : -1;
        try
        {
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            return SmartCdCatalogProCsvReader.HasReportHeader(stream);
        }
        finally
        {
            if (initialPosition >= 0)
            {
                stream.Position = initialPosition;
            }
        }
    }

    public async Task ReadAsync(string sourcePath, ICatalog catalog, CancellationToken cancellationToken = default)
    {
        var metadata = new Dictionary<string, object?>(StringComparer.Ordinal);
        await catalog.Items.ReplaceAsync(ReadRecordsAsync(sourcePath, metadata, cancellationToken), cancellationToken);
        foreach (var (name, value) in metadata)
        {
            catalog.Properties[name] = value;
        }
    }

    private static async IAsyncEnumerable<CatalogItem> ReadRecordsAsync(
        string path, Dictionary<string, object?> metadata, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var (records, summary) = await Task.Run(() =>
        {
            using var stream = File.OpenRead(path);
            var disks = SmartCdCatalogProCsvReader.Read(stream, cancellationToken);
            var rows = SmartCdCatalogProCsvHierarchy.Build(disks, cancellationToken, out var importSummary);
            return (rows, importSummary);
        }, cancellationToken).ConfigureAwait(false);
        metadata["importSummary"] = summary;
        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return record;
        }
    }
}
