using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.VisualBasic.FileIO;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Models;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Parsing;

internal static class SmartCdCatalogProCsvReader
{
    private const int HeaderProbeBytes = 16 * 1024;
    private const int MaxReportBytes = 64 * 1024 * 1024;
    private static readonly string[] Columns = ["Name", "Size", "Type", "Modified", "Path"];

    public static bool HasReportHeader(Stream stream)
    {
        var bytes = new byte[HeaderProbeBytes];
        var length = stream.ReadAtLeast(bytes, bytes.Length, false);
        using var parser = CreateParser(new StreamReader(new MemoryStream(bytes, 0, length), Encoding.Latin1));
        try
        {
            ReadHeader(parser, parser.ReadFields());
            return true;
        }
        catch (SmartCdCatalogProInvalidCsvException)
        {
            return false;
        }
        catch (MalformedLineException)
        {
            return false;
        }
    }

    public static List<SmartCdCatalogProCsvDisk> Read(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (stream.Length > MaxReportBytes)
        {
            throw new SmartCdCatalogProFileLimitException(MaxReportBytes);
        }

        try
        {
            return Read(stream, new UTF8Encoding(false, throwOnInvalidBytes: true), cancellationToken);
        }
        catch (DecoderFallbackException)
        {
            stream.Position = 0;
            var windows1252 = CodePagesEncodingProvider.Instance.GetEncoding(1252)!;
            return Read(stream, windows1252, cancellationToken);
        }
    }

    private static List<SmartCdCatalogProCsvDisk> Read(
        Stream stream, Encoding encoding, CancellationToken cancellationToken)
    {
        using var parser = CreateParser(new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: true,
            leaveOpen: true));
        var disks = new List<SmartCdCatalogProCsvDisk>();
        try
        {
            var disk = ReadHeader(parser, parser.ReadFields());
            disks.Add(disk);
            while (!parser.EndOfData)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var line = parser.LineNumber;
                var fields = parser.ReadFields();
                if (IsDiskMarker(fields))
                {
                    disk = ReadHeader(parser, fields);
                    disks.Add(disk);
                    continue;
                }

                if (fields is not [var name, var size, var type, var modified, var path])
                {
                    throw new SmartCdCatalogProInvalidCsvException(line);
                }

                disk.Rows.Add(new SmartCdCatalogProCsvRow(name, size, type, modified, path));
            }
        }
        catch (MalformedLineException exception)
        {
            throw new SmartCdCatalogProInvalidCsvException(exception.LineNumber, exception);
        }

        return disks;
    }

    private static SmartCdCatalogProCsvDisk ReadHeader(TextFieldParser parser, string[]? marker)
    {
        if (!IsDiskMarker(marker))
        {
            throw new SmartCdCatalogProInvalidCsvException(1);
        }

        var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (!parser.EndOfData)
        {
            var line = parser.LineNumber;
            var fields = parser.ReadFields();
            if (fields is not null && fields.SequenceEqual(Columns, StringComparer.OrdinalIgnoreCase)
                && metadata.ContainsKey("Name") && metadata.ContainsKey("Disk ID"))
            {
                return new SmartCdCatalogProCsvDisk(metadata, []);
            }

            if (fields is not [var entry] || metadata.Count >= 32)
            {
                throw new SmartCdCatalogProInvalidCsvException(line);
            }

            var separator = entry.IndexOf(':');
            if (separator <= 0 || !metadata.TryAdd(entry[..separator].Trim(), entry[(separator + 1)..].Trim()))
            {
                throw new SmartCdCatalogProInvalidCsvException(line);
            }
        }

        throw new SmartCdCatalogProInvalidCsvException(parser.LineNumber);
    }

    private static bool IsDiskMarker(string[]? fields) =>
        fields is [var marker] && marker.Equals("DISK", StringComparison.OrdinalIgnoreCase);

    private static TextFieldParser CreateParser(TextReader reader) => new(reader)
    {
        Delimiters = [";"],
        HasFieldsEnclosedInQuotes = true,
        TrimWhiteSpace = false
    };
}
