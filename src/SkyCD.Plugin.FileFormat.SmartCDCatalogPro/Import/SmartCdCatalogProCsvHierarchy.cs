using System;
using SkyCD.SDK.Database.Catalog.Items;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Models;

using SkyCD.SDK.Database.Catalog.Properties;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Import;

internal static class SmartCdCatalogProCsvHierarchy
{
    private const string CensorMarker = "UNREGISTERED VERSION";
    private static readonly CultureInfo ReportCulture = CultureInfo.GetCultureInfo("en-US");

    public static List<CatalogItem> Build(
        IReadOnlyList<SmartCdCatalogProCsvDisk> disks, CancellationToken cancellationToken,
        out SmartCdCatalogProCsvImportSummary summary)
    {
        var records = new List<CatalogItem>();
        var reportRows = 0;
        var censoredRows = 0;
        var importedRows = 0;
        for (var index = 0; index < disks.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var disk = disks[index];
            var mediaId = $"media:scdc-csv:{index + 1}";
            var diskCensoredRows = 0;
            var entries = new List<(SmartCdCatalogProCsvRow Row, string Path, string ParentPath)>();
            foreach (var row in disk.Rows)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (IsCensored(row.Name) || IsCensored(row.Size) || IsCensored(row.Type) ||
                    IsCensored(row.Modified) || IsCensored(row.Path))
                {
                    diskCensoredRows++;
                }

                if (TryGetPath(row.Path, out var parentPath) && IsPathSegment(row.Name))
                {
                    entries.Add((row, parentPath + row.Name + '\\', parentPath));
                }
            }

            var imported = new Dictionary<string, (CatalogItem Record, bool IsArchiveMember)>(
                StringComparer.OrdinalIgnoreCase);
            // The report stores a containing path, including for members under an archive file.
            // Resolve shallower entries first so an ambiguous or missing owner cannot be invented.
            foreach (var group in entries.GroupBy(entry => entry.Path, StringComparer.OrdinalIgnoreCase)
                         .OrderBy(group => group.Key.Count(character => character == '\\')))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (group.Count() != 1)
                {
                    continue;
                }

                var (row, path, parentPath) = group.First();
                if (IsCensored(row.Type) || string.IsNullOrWhiteSpace(row.Type))
                {
                    continue;
                }

                var isArchiveMember = false;
                string parentId;
                if (IsRoot(parentPath))
                {
                    parentId = mediaId;
                }
                else if (imported.TryGetValue(parentPath, out var parent))
                {
                    parentId = parent.Record.Id;
                    isArchiveMember = parent.IsArchiveMember || parent.Record.Kind == CatalogItemKind.File;
                }
                else
                {
                    continue;
                }

                var id = $"{mediaId}:entry:{imported.Count + 1}";
                imported.Add(path, (CreateEntry(row, id, parentId, path.TrimEnd('\\'), isArchiveMember), isArchiveMember));
            }

            var properties = disk.Metadata.ToDictionary(
                pair => $"Report {pair.Key}", pair => (object?)pair.Value, StringComparer.OrdinalIgnoreCase);
            properties[KnownPropertyKeys.VolumeLabel] = disk.Metadata.GetValueOrDefault("Label");
            properties[KnownPropertyKeys.DriveType] = disk.Metadata.GetValueOrDefault("Disk type");
            properties["Report Censored Rows"] = diskCensoredRows;
            properties["Report Skipped Rows"] = disk.Rows.Count - imported.Count;
            var name = disk.Metadata["Name"];
            var media = new CatalogItem(mediaId,
                !string.IsNullOrWhiteSpace(name) && !IsCensored(name) ? name : $"Disk {index + 1}",
                CatalogItemKind.Media)
            {
                ContentsState = disk.Rows.Count == imported.Count
                    ? CatalogItemContentsState.Known
                    : CatalogItemContentsState.Incomplete,
                Properties = new SkyCD.SDK.Database.Catalog.Properties.PropertiesCollection(properties)
            };

            var childCounts = imported.Values.GroupBy(entry => entry.Record.ParentId!)
                .ToDictionary(group => group.Key, group => group.LongCount());
            records.Add(media with { ChildrenCount = childCounts.GetValueOrDefault(media.Id) });
            records.AddRange(imported.Values.Select(entry =>
                entry.Record with { ChildrenCount = childCounts.GetValueOrDefault(entry.Record.Id) }));
            reportRows += disk.Rows.Count;
            censoredRows += diskCensoredRows;
            importedRows += imported.Count;
        }

        summary = new SmartCdCatalogProCsvImportSummary(
            disks.Count, reportRows, importedRows, censoredRows, reportRows - importedRows);
        return records;
    }

    private static CatalogItem CreateEntry(
        SmartCdCatalogProCsvRow row, string id, string parentId, string fullName, bool isArchiveMember)
    {
        var kind = row.Type.Equals("File Folder", StringComparison.OrdinalIgnoreCase)
            ? CatalogItemKind.Folder
            : CatalogItemKind.File;
        var size = ParseSize(row.Size);
        var properties = new Dictionary<string, object?>
        {
            ["Report Type"] = row.Type,
            [isArchiveMember ? "SourcePath" : KnownPropertyKeys.FullName] = fullName,
            ["IsArchive"] = isArchiveMember
        };
        if (IsCensored(row.Size))
        {
            properties["Report Size Censored"] = true;
        }
        else
        {
            properties["Report Size"] = row.Size;
        }

        if (DateTime.TryParseExact(row.Modified, "M/d/yyyy h:mm tt", ReportCulture, DateTimeStyles.None,
                out var modified))
        {
            properties[KnownPropertyKeys.LastWriteTime] = modified.ToString("O", CultureInfo.InvariantCulture);
        }
        else if (!string.IsNullOrEmpty(row.Modified) && !IsCensored(row.Modified))
        {
            properties["Report Modified"] = row.Modified;
        }

        return new CatalogItem(id, row.Name, kind)
        {
            ParentId = parentId,
            Size = kind == CatalogItemKind.File ? size.GetValueOrDefault() : 0,
            Properties = new SkyCD.SDK.Database.Catalog.Properties.PropertiesCollection(properties)
        };
    }

    private static long? ParseSize(string text)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts is not [var number, var unit] ||
            !decimal.TryParse(number, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint,
                ReportCulture, out var amount))
        {
            return null;
        }

        var multiplier = unit.ToUpperInvariant() switch
        {
            "B" or "BYTE" or "BYTES" => 1L,
            "KB" => 1L << 10,
            "MB" => 1L << 20,
            "GB" => 1L << 30,
            "TB" => 1L << 40,
            _ => 0
        };

        return multiplier > 0 && amount <= (decimal)long.MaxValue / multiplier
            ? (long)(amount * multiplier)
            : null;
    }

    private static bool TryGetPath(string source, out string path)
    {
        path = source.Replace('/', '\\').TrimEnd('\\') + '\\';
        if (path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] == '\\')
        {
            return path.Length == 3 || path[3..^1].Split('\\').All(IsPathSegment);
        }

        return path.StartsWith(@"\\", StringComparison.Ordinal) &&
               path[2..^1].Split('\\') is { Length: >= 2 } segments &&
               segments.All(IsPathSegment);
    }

    private static bool IsRoot(string path) => path.Length == 3 ||
        (path.StartsWith(@"\\", StringComparison.Ordinal) && path.Count(character => character == '\\') == 4);

    private static bool IsPathSegment(string value) =>
        !string.IsNullOrWhiteSpace(value) && value is not "." and not ".." && !IsCensored(value) &&
        value.IndexOfAny(['\\', '/', ':', '\0', '\r', '\n']) < 0;

    private static bool IsCensored(string value) =>
        value.Trim().Equals(CensorMarker, StringComparison.OrdinalIgnoreCase);
}
