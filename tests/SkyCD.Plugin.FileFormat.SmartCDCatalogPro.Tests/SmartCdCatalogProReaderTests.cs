using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;
using SkyCD.SDK.Models;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro;
using Xunit;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Models;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests;

public sealed class SmartCdCatalogProReaderTests
{
    private readonly SmartCdCatalogProPlugin plugin = new(TestTemporaryFiles.Instance, new RecordingTranslationService());

    [Fact]
    public async Task ReadAsync_MapsMediaRootsAndHierarchy()
    {
        var document = await ImportAsync();

        var roots = document.Rows.Where(row => row.Kind == CatalogItemKind.Media).ToList();
        Assert.Equal(2, roots.Count);
        Assert.Equal("MUSIC_01", roots.Single(row => row.Id == "media:scdc:1").Name);
        Assert.Equal("\\\\server\\share\\", roots.Single(row => row.Id == "media:scdc:2").Name);

        Assert.Equal(CatalogItemKind.Folder, Node(document, "folder:scdc:1:1000").Kind);
        Assert.Equal("media:scdc:1", Node(document, "folder:scdc:1:1000").ParentId);

        var sub = Node(document, "folder:scdc:1:1007");
        Assert.Equal("Sub", sub.Name);
        Assert.Equal("folder:scdc:1:1000", sub.ParentId);

        var deep = Node(document, "file:scdc:1:1008");
        Assert.Equal("deep.bin", deep.Name);
        Assert.Equal("folder:scdc:1:1007", deep.ParentId);
        Assert.Equal(42L, deep.Size);

        Assert.Equal("folder:scdc:2:1100", Node(document, "file:scdc:2:1101").ParentId);
        Assert.Equal("folder:scdc:2:1100", Node(document, "file:scdc:2:1102").ParentId);

        Assert.Equal(2, document.Summary.MediaRootCount);
        Assert.Equal(3, document.Summary.FolderCount);
        Assert.Equal(9, document.Summary.FileCount);
    }

    [Fact]
    public async Task ReadAsync_PreservesNamesSizesAndMetadata()
    {
        var document = await ImportAsync();

        var audio = Node(document, "file:scdc:1:1001");
        Assert.Equal("söng ☃.mp3", audio.Name);
        Assert.Equal(9876543210L, audio.Size);
        Assert.True(Prop<bool>(audio, "IsAudio"));
        Assert.Equal((short)3, Prop<short>(audio, KnownPropertyKeys.TrackNumber));
        Assert.Equal(225d, Prop<double>(audio, KnownPropertyKeys.Duration));
        Assert.Equal("mp3", Prop<string>(audio, "Extension"));
        Assert.Equal("Compressed", Prop<string>(audio, KnownPropertyKeys.Attributes));
        Assert.Equal("audio comment", Prop<string>(audio, KnownPropertyKeys.Comment));
        Assert.StartsWith("2021-01-01T01:01:01", Prop<string>(audio, KnownPropertyKeys.CreationTime));
        Assert.Equal("E:\\Albums\\söng ☃.mp3", Prop<string>(audio, KnownPropertyKeys.FullName));

        Assert.Equal(0L, Node(document, "file:scdc:1:1002").Size);
        Assert.Equal(1099511627776L, Node(document, "file:scdc:1:1006").Size);

        var root = Node(document, "media:scdc:1");
        Assert.Equal("MUSIC1", Prop<string>(root, KnownPropertyKeys.VolumeLabel));
        Assert.Equal("CDFS", Prop<string>(root, KnownPropertyKeys.DriveFormat));
        Assert.Equal("CD-ROM", Prop<string>(root, KnownPropertyKeys.DriveType));
        Assert.Equal(734_003_200d, Prop<double>(root, KnownPropertyKeys.TotalSize));
        Assert.Equal(0d, Prop<double>(root, KnownPropertyKeys.TotalFreeSpace));
        Assert.Equal("Archive", Prop<string>(root, KnownPropertyKeys.Attributes));

        var unicode = Node(document, "file:scdc:2:1102");
        Assert.Equal("crème brûlée.txt", unicode.Name);
    }

    [Fact]
    public async Task ReadAsync_MapsRenameState()
    {
        var document = await ImportAsync();
        var renamed = Node(document, "file:scdc:1:1003");

        Assert.Equal("actual.log", renamed.Name);
        Assert.Equal("renamed.log", Prop<string>(renamed, "ElementName"));
        Assert.Equal("actual.log", Prop<string>(renamed, "RealName"));
        Assert.True(Prop<bool>(renamed, "IsRenamed"));
        Assert.Equal("E:\\Albums\\actual.log", Prop<string>(renamed, KnownPropertyKeys.FullName));
    }

    [Fact]
    public async Task ReadAsync_MapsArchiveMetadata()
    {
        var document = await ImportAsync();
        var archived = Node(document, "file:scdc:1:1005");

        Assert.True(Prop<bool>(archived, "IsArchive"));
        Assert.DoesNotContain(KnownPropertyKeys.FullName, archived.Properties.Keys);
        Assert.Equal(456L, Prop<long>(archived, "UnpackedSize"));
        Assert.Equal(2, Prop<int>(archived, "ScannedArchives"));
        Assert.True(Prop<bool>(archived, "IsAudio"));
    }

    [Fact]
    public async Task ReadAsync_MapsClassificationsBorrowerAndLoanHistory()
    {
        var document = await ImportAsync();
        var firstRoot = Node(document, "media:scdc:1");

        Assert.Equal("Music / Rock", Prop<string>(firstRoot, "Category"));
        Assert.Equal(2, Prop<int>(firstRoot, "CategoryId"));
        Assert.Equal("Shelf A", Prop<string>(firstRoot, "Box"));
        Assert.Equal(1, Prop<int>(firstRoot, "BoxId"));
        Assert.Equal("Alice", Prop<string>(firstRoot, "Borrower"));
        Assert.Equal(1, Prop<int>(firstRoot, "BorrowerId"));
        Assert.True(Prop<bool>(firstRoot, "IsLent"));
        Assert.Contains("lent", Prop<string>(firstRoot, "LoanHistory"), StringComparison.Ordinal);

        var secondRoot = Node(document, "media:scdc:2");
        Assert.False(secondRoot.Properties.ContainsKey("Borrower"));
        Assert.Equal(1, Prop<int>(secondRoot, "LoanHistoryCount"));
        Assert.Contains(
            "2020-01-01 -> 2020-02-01: lent: old loan",
            Prop<string>(secondRoot, "LoanHistory"),
            StringComparison.Ordinal);

        Assert.True(Prop<bool>(firstRoot, "AccessModeDefaultIsFull"));
        Assert.True(Prop<bool>(firstRoot, "AccessModeFullPasswordSet"));
        Assert.True(Prop<bool>(firstRoot, "AccessModeReadOnlyPasswordSet"));

        // Application passwords and borrower contact data are never imported.
        var importedStrings = document.Rows.SelectMany(row => row.Properties.Values).OfType<string>().ToList();
        Assert.DoesNotContain(importedStrings, value => value.Contains("secret", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(importedStrings, value => value.Contains("alice@example.test", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(importedStrings, value => value.Contains("555-", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReadAsync_UsesIdHierarchyInsteadOfCachedCatpath()
    {
        var document = await ImportAsync();
        var root = Node(document, "media:scdc:1");

        Assert.Equal("Music / Rock", Prop<string>(root, "Category"));
        Assert.DoesNotContain(
            root.Properties.Values.OfType<string>(),
            value => value.Contains("WRONG", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReadAsync_WithMissingCoreTable_ReturnsSchemaError()
    {
        using var stream = await SmartCdCatalogProFixture.CreateAsync(
            SmartCdCatalogProFixture.Password,
            async writer =>
            {
                await writer.CreateTableAsync("CDs", SmartCdCatalogProFixture.CdsColumns(true));
                await writer.CreateTableAsync("Paths", SmartCdCatalogProFixture.PathsColumns(true));
            });

        var result = await Assert.ThrowsAsync<SmartCdCatalogProRequiredTableMissingException>(() => SmartCdCatalogProFixture.ReadReportAsync(plugin, stream));
        Assert.Contains("schema", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Elements", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadAsync_WithMissingCoreColumn_ReturnsSchemaError()
    {
        using var stream = await SmartCdCatalogProFixture.CreateAsync(
            SmartCdCatalogProFixture.Password,
            async writer =>
            {
                await writer.CreateTableAsync("CDs", SmartCdCatalogProFixture.CdsColumns(true));
                await writer.CreateTableAsync("Paths", SmartCdCatalogProFixture.PathsColumns(true));
                await writer.CreateTableAsync(
                    "Elements",
                    SmartCdCatalogProFixture.ElementsColumns(true)
                        .Where(column => !column.Name.Equals("ElementName", StringComparison.OrdinalIgnoreCase))
                        .ToList());
            });

        var result = await Assert.ThrowsAsync<SmartCdCatalogProRequiredColumnMissingException>(() => SmartCdCatalogProFixture.ReadReportAsync(plugin, stream));
        Assert.Contains("ElementName", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadAsync_WithWrongPassword_ReturnsPasswordError()
    {
        using var stream = await SmartCdCatalogProFixture.CreateAsync("another-password", async writer =>
        {
            await SmartCdCatalogProFixture.CreateStandardSchemaAsync(writer);
            await SmartCdCatalogProFixture.SeedStandardDataAsync(writer);
        });

        var result = await Assert.ThrowsAsync<SmartCdCatalogProRejectedPasswordException>(() => SmartCdCatalogProFixture.ReadReportAsync(plugin, stream));
        Assert.Contains("password", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadAsync_WithDanglingPath_RejectsCatalog()
    {
        using var stream = await CreateWithAdditionalElementAsync(
            ("ID", 2000),
            ("IDPATH", 999),
            ("ElementName", "dangling.txt"),
            ("IsFolder", false), ("IsRenamed", false), ("ReadOnly", false), ("Archive", false),
            ("Hidden", false), ("System", false), ("Compressed", false), ("IsAudio", false));

        var result = await Assert.ThrowsAsync<SmartCdCatalogProMissingPathException>(() => SmartCdCatalogProFixture.ReadReportAsync(plugin, stream));
        Assert.Contains("missing path", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadAsync_WithFileOwningNonArchivePath_RejectsCatalog()
    {
        using var stream = await CreateWithAdditionalElementAsync(
            ("ID", 2000),
            ("IDPATH", 100),
            ("IDPATHSELF", 101),
            ("ElementName", "not-an-archive.txt"),
            ("IsFolder", false), ("IsRenamed", false), ("ReadOnly", false), ("Archive", false),
            ("Hidden", false), ("System", false), ("Compressed", false), ("IsAudio", false));

        await Assert.ThrowsAsync<SmartCdCatalogProFileOwnsFolderPathException>(() =>
            SmartCdCatalogProFixture.ReadReportAsync(plugin, stream));
    }

    [Fact]
    public async Task ReadAsync_WithDuplicateIds_RejectsCatalog()
    {
        using var stream = await SmartCdCatalogProFixture.CreateAsync(
            SmartCdCatalogProFixture.Password,
            async writer =>
            {
                await SmartCdCatalogProFixture.CreateStandardSchemaAsync(writer, usePrimaryKeys: false);
                await SmartCdCatalogProFixture.SeedStandardDataAsync(writer);
                await writer.InsertRowAsync("CDs", SmartCdCatalogProFixture.Row(
                    ("IDCD", 1),
                    ("ReadOnly", false),
                    ("Archive", false),
                    ("Hidden", false),
                    ("System", false),
                    ("Compressed", false),
                    ("IsLend", false),
                    ("IsFolder", false),
                    ("IsAudio", false)));
            });

        var result = await Assert.ThrowsAsync<SmartCdCatalogProDuplicateIdException>(() => SmartCdCatalogProFixture.ReadReportAsync(plugin, stream));
        Assert.Contains("duplicate", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadAsync_WithHierarchyCycle_RejectsCatalog()
    {
        using var stream = await SmartCdCatalogProFixture.CreateAsync(
            SmartCdCatalogProFixture.Password,
            async writer =>
            {
                await SmartCdCatalogProFixture.CreateStandardSchemaAsync(writer);
                await SmartCdCatalogProFixture.SeedStandardDataAsync(writer);
                await writer.InsertRowAsync("Paths", SmartCdCatalogProFixture.Row(
                    ("IDPATH", 120), ("IDCD", 1), ("Path", "E:\\Cycle\\"), ("IsArchive", false)));
                await writer.InsertRowAsync("Elements", SmartCdCatalogProFixture.Row(
                    ("ID", 2000), ("IDPATH", 120), ("IDPATHSELF", 120), ("ElementName", "Loop"),
                    ("IsFolder", true), ("IsRenamed", false), ("ReadOnly", false), ("Archive", false),
                    ("Hidden", false), ("System", false), ("Compressed", false), ("IsAudio", false)));
            });

        var result = await Assert.ThrowsAsync<SmartCdCatalogProFolderCycleException>(() => SmartCdCatalogProFixture.ReadReportAsync(plugin, stream));
        Assert.Contains("cycle", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadAsync_WithInvalidSizes_OmitsSizesAndReportsDiagnostics()
    {
        using var stream = await SmartCdCatalogProFixture.CreateAsync(
            SmartCdCatalogProFixture.Password,
            async writer =>
            {
                await SmartCdCatalogProFixture.CreateStandardSchemaAsync(writer);
                await SmartCdCatalogProFixture.SeedStandardDataAsync(writer);
                await InsertSizedFileAsync(writer, 3000, -5d);
                await InsertSizedFileAsync(writer, 3001, 1.5d);
                await InsertSizedFileAsync(writer, 3002, double.MaxValue);
            });

        var document = await SmartCdCatalogProFixture.ReadReportAsync(plugin, stream);
        foreach (var id in new[] { "file:scdc:1:3000", "file:scdc:1:3001", "file:scdc:1:3002" })
        {
            Assert.Equal(0L, Node(document, id).Size);
        }

        Assert.True(document.Summary.Diagnostics.Count >= 3);
    }

    [Fact]
    public async Task ReadAsync_WithCancellation_Throws()
    {
        using var stream = await SmartCdCatalogProFixture.CreateCatalogAsync();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            SmartCdCatalogProFixture.ReadReportAsync(plugin, stream, cancellation.Token));
    }

    [Fact]
    public async Task ReadAsync_DoesNotModifySourceOrCreateLockFile()
    {
        using var catalog = await SmartCdCatalogProFixture.CreateCatalogAsync();
        using var workspace = new TestWorkspace();
        var path = workspace.CreateFile("source.scdc", catalog.ToArray());

        var before = await File.ReadAllBytesAsync(path);
        await SmartCdCatalogProFixture.ReadReportAsync(plugin, path);

        Assert.Equal(before, await File.ReadAllBytesAsync(path));
        Assert.False(File.Exists(Path.ChangeExtension(path, ".ldb")));
        Assert.False(File.Exists(path + ".jdw-journal"));
    }

    private async Task<SmartCdCatalogProReportDocument> ImportAsync()
    {
        using var stream = await SmartCdCatalogProFixture.CreateCatalogAsync();
        return await SmartCdCatalogProFixture.ReadReportAsync(plugin, stream);
    }

    private static async Task<MemoryStream> CreateWithAdditionalElementAsync(params (string Column, object? Value)[] values)
    {
        return await SmartCdCatalogProFixture.CreateAsync(
            SmartCdCatalogProFixture.Password,
            async writer =>
            {
                await SmartCdCatalogProFixture.CreateStandardSchemaAsync(writer);
                await SmartCdCatalogProFixture.SeedStandardDataAsync(writer);
                await writer.InsertRowAsync("Elements", SmartCdCatalogProFixture.Row(values));
            });
    }

    private static async Task InsertSizedFileAsync(JetDatabaseWriter.AccessWriter writer, int id, double size)
    {
        await writer.InsertRowAsync("Elements", SmartCdCatalogProFixture.Row(
            ("ID", id), ("IDPATH", 101), ("ElementName", $"bad-{id}.bin"), ("ElementSize", size),
            ("IsFolder", false), ("IsRenamed", false), ("ReadOnly", false), ("Archive", false),
            ("Hidden", false), ("System", false), ("Compressed", false), ("IsAudio", false)));
    }

    private static CatalogItem Node(SmartCdCatalogProReportDocument document, string nodeId) =>
        document.Rows.Single(row => row.Id == nodeId);

    private static T Prop<T>(CatalogItem row, string key)
    {
        var properties = row.Properties;
        Assert.True(properties.TryGetValue(key, out var value), $"Expected property '{key}'.");
        return Assert.IsType<T>(value);
    }
}
