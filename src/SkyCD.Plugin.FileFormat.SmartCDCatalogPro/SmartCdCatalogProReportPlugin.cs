using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Import;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Parsing;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.FileFormats;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro;

public sealed class SmartCdCatalogProReportPlugin : IFileReader, IContentAwareFileFormatCapability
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

    public FileReadResult ReadAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        var metadata = new Dictionary<string, object?>(StringComparer.Ordinal);
        return new FileReadResult(ReadRecordsAsync(sourcePath, metadata, cancellationToken), metadata);
    }

    private static async IAsyncEnumerable<CatalogRecord> ReadRecordsAsync(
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
