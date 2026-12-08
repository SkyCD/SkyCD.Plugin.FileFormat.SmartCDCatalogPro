using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Storage;

internal static class TemporaryDatabase
{
    private const int CopyBufferSize = 81920;

    /// <summary>
    /// Snapshots <paramref name="source"/> into a new temporary file. When the stream length is known
    /// it is checked before copying and, in every case, the copied byte count is bounded while the data
    /// streams; exceeding <paramref name="maxBytes"/> throws the exception produced by
    /// <paramref name="limitExceeded"/>. Any partial file is removed when the copy fails.
    /// </summary>
    public static IPluginTemporaryFileLease CopyFrom(
        IPluginTemporaryFileService temporaryFiles,
        Stream source,
        string extension,
        long maxBytes = long.MaxValue,
        Func<long, Exception>? limitExceeded = null,
        CancellationToken cancellationToken = default) =>
        CopyFromAsync(temporaryFiles, source, extension, maxBytes, limitExceeded, cancellationToken)
            .GetAwaiter()
            .GetResult();

    /// <inheritdoc cref="CopyFrom"/>
    public static async Task<IPluginTemporaryFileLease> CopyFromAsync(
        IPluginTemporaryFileService temporaryFiles,
        Stream source,
        string extension,
        long maxBytes = long.MaxValue,
        Func<long, Exception>? limitExceeded = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var database = temporaryFiles.Create("catalog" + extension);
        try
        {
            if (source.CanSeek && source.Length - source.Position > maxBytes)
            {
                throw LimitException(maxBytes, limitExceeded);
            }

            var options = new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Share = FileShare.None,
                Options = FileOptions.Asynchronous | FileOptions.SequentialScan
            };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            await using (var target = new FileStream(database.Path, options))
            {
                var buffer = new byte[CopyBufferSize];
                long total = 0;
                int read;
                while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) != 0)
                {
                    total += read;
                    if (total > maxBytes)
                    {
                        throw LimitException(maxBytes, limitExceeded);
                    }

                    await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                }
            }

            return database;
        }
        catch
        {
            database.Dispose();
            throw;
        }
    }

    private static Exception LimitException(long maxBytes, Func<long, Exception>? limitExceeded) =>
        limitExceeded?.Invoke(maxBytes)
        ?? new IOException($"The temporary database exceeds the {maxBytes} byte limit.");
}
