using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.SDK.Services;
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
public sealed class SmartCdCatalogProPlugin(IPluginTemporaryFileService temporaryFiles) : IFileFormatPluginCapability, IContentAwareFileFormatCapability
{
    private const string DatabaseFileName = "catalog.scdc";
    private const long MaxDatabaseBytes = 2L * 1024 * 1024 * 1024;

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

    public async Task<FileFormatReadResult> ReadAsync(
        FileFormatReadRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            request.Progress?.Report(5);
            using var workspace = temporaryFiles.CreateDirectory();
            await CopyCatalogAsync(request.Source, workspace, cancellationToken).ConfigureAwait(false);
            var databasePath = workspace.GetFilePath(DatabaseFileName);
            cancellationToken.ThrowIfCancellationRequested();

            using (var headerStream = new FileStream(
                       databasePath,
                       FileMode.Open,
                       FileAccess.Read,
                       FileShare.Read))
            {
                SmartCdCatalogProRecognizer.ThrowIfInvalidHeader(headerStream);
            }

            var snapshot = await SmartCdCatalogProReader.ReadAsync(databasePath, request.Progress, cancellationToken)
                .ConfigureAwait(false);
            var rows = SmartCdCatalogProHierarchyBuilder.Build(
                snapshot,
                request.Progress,
                cancellationToken,
                out var summary);

            request.Progress?.Report(100);
            return new FileFormatReadResult
            {
                Success = true,
                Payload = new SmartCdCatalogProReportDocument(rows, summary)
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new FileFormatReadResult
            {
                Success = false,
                Error = exception.Message
            };
        }
    }

    public Task<FileFormatWriteResult> WriteAsync(
        FileFormatWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new FileFormatWriteResult
        {
            Success = false,
            Error = "Smart CD Catalog PRO import is read-only."
        });
    }

    private static async Task CopyCatalogAsync(
        Stream source, IPluginTemporaryDirectoryLease workspace, CancellationToken cancellationToken)
    {
        if (source.CanSeek && source.Length - source.Position > MaxDatabaseBytes)
        {
            throw LimitExceeded();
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
                throw LimitExceeded();
            }

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }
    }

    private static SmartCdCatalogProInvalidFormatException LimitExceeded() =>
        new($"the database exceeds the supported {MaxDatabaseBytes} byte limit");
}
