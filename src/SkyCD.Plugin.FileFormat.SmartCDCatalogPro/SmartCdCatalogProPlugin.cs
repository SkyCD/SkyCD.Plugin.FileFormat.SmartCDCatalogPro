using System.Collections.Generic;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;
using System.Runtime.CompilerServices;

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Detection;
using SkyCD.SDK.FileFormats.Reading;
using SkyCD.SDK.FileSystem.Temporary;
using SkyCD.SDK.Localization;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Import;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Models;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Parsing;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro;

/// <summary>
/// Import-only file format plugin for Smart CD Catalog PRO <c>.scdc</c> catalogs. The
/// catalogs are renamed Jet 4 databases; content detection requires both the Jet
/// signature and the expected application schema.
/// </summary>
public sealed class SmartCdCatalogProPlugin : IFileReaderCapability, IContentAwareFileFormatCapability
{
    private const string DatabaseFileName = "catalog.scdc";
    private const long MaxDatabaseBytes = 2L * 1024 * 1024 * 1024;

    private readonly ITemporaryFileService temporaryFiles;

    public SmartCdCatalogProPlugin(ITemporaryFileService temporaryFiles, ITranslationService registry)
    {
        this.temporaryFiles = temporaryFiles;
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(SmartCdCatalogProPlugin).Assembly,
            "SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Translations."));
    }

    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "smart-cd-catalog-pro-scdc",
            DisplayName: "Smart CD Catalog PRO Catalog (*.scdc)",
            Extensions: [".scdc"],
            MimeTypes: ["application/vnd.smart-cd-catalog-pro.scdc"],
            CanRead: true,
            CanWrite: false);

    /// <summary>
    /// Verifies the Jet 4 signature and the Smart CD Catalog PRO core schema. The stream
    /// position is restored before returning. A database with a valid Jet container but a
    /// different schema is not claimed.
    /// </summary>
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

            if (!SmartCdCatalogProRecognizer.HasJet4Signature(stream))
            {
                return false;
            }

            using var workspace = temporaryFiles.CreateDirectory();
            CopyCatalogAsync(stream, workspace, CancellationToken.None).GetAwaiter().GetResult();
            return SmartCdCatalogProReader.HasExpectedSchemaAsync(workspace.GetFilePath(DatabaseFileName), CancellationToken.None)
                .GetAwaiter()
                .GetResult();
        }
        catch
        {
            return false;
        }
        finally
        {
            if (initialPosition >= 0 && stream.CanSeek)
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

    private async IAsyncEnumerable<CatalogItem> ReadRecordsAsync(string path,
        Dictionary<string, object?> metadata, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var workspace = temporaryFiles.CreateDirectory();
        await using (var source = File.OpenRead(path))
        {
            await CopyCatalogAsync(source, workspace, cancellationToken).ConfigureAwait(false);
        }

        var databasePath = workspace.GetFilePath(DatabaseFileName);
        using (var headerStream = File.OpenRead(databasePath))
        {
            SmartCdCatalogProRecognizer.ThrowIfInvalidHeader(headerStream);
        }

        var snapshot = await SmartCdCatalogProReader.ReadAsync(databasePath, null, cancellationToken)
            .ConfigureAwait(false);
        var rows = SmartCdCatalogProHierarchyBuilder.Build(snapshot, null, cancellationToken, out var summary);
        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return row;
        }

        metadata["importSummary"] = summary;
    }

    private static async Task CopyCatalogAsync(
        Stream source, ITemporaryDirectoryLease workspace, CancellationToken cancellationToken)
    {
        if (source.CanSeek && source.Length - source.Position > MaxDatabaseBytes)
        {
            throw new SmartCdCatalogProFileLimitException(MaxDatabaseBytes);
        }

        await using var target = workspace.CreateFile(DatabaseFileName);
        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) != 0)
        {
            total += read;
            if (total > MaxDatabaseBytes)
            {
                throw new SmartCdCatalogProFileLimitException(MaxDatabaseBytes);
            }

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }
    }
}
