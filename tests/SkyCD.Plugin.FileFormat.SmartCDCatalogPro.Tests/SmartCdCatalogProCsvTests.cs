using SkyCD.Testing;
using System;
using SkyCD.SDK.Models;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Models;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Properties;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests;

public sealed class SmartCdCatalogProCsvTests
{
    private readonly SmartCdCatalogProReportPlugin plugin = new();

    [Theory]
    [InlineData("skycd-export.csv", null, true)]
    [InlineData("skycd-export.csv", "report.bin", true)]
    [InlineData("catalog.scdc", "report.csv", false)]
    public void CanHandleContent_RecognizesOnlyTheReport(string fixtureName, string? fileName, bool expected)
    {
        using var stream = File.OpenRead(FixturePath(fixtureName));
        stream.Position = 10;

        Assert.Equal(expected, plugin.CanHandleContent(stream, fileName));
        Assert.Equal(10, stream.Position);
        Assert.Equal("smart-cd-catalog-pro-csv", plugin.SupportedFormat.FormatId);
        Assert.True(plugin.SupportedFormat.CanRead);
        Assert.False(plugin.SupportedFormat.CanWrite);
    }

    [Fact]
    public async Task ReadAsync_ImportsTheGenuineCensoredReport()
    {
        using var result = new InMemoryCatalogRepository();
        await plugin.ReadAsync(FixturePath("skycd-export.csv"), result);
        var rows = await result.Items.GetAll().ToListAsync();
        var summary = Assert.IsType<SmartCdCatalogProCsvImportSummary>(result.Properties["importSummary"]);
        Assert.Equal(new SmartCdCatalogProCsvImportSummary(1, 14_742, 2_804, 6_193, 11_938), summary);

        var media = Assert.Single(rows, row => row.Kind == CatalogItemKind.Media);
        Assert.Equal("Disk S:", media.Name);
        Assert.Equal("Others", media.Properties["Report Category"]);
        Assert.Equal("1", media.Properties["Report Disk ID"]);
        Assert.Equal("850,530 KB", media.Properties["Report Data size"]);
        Assert.Equal("Hard disk", media.Properties[KnownPropertyKeys.DriveType]);
        Assert.Equal(CatalogItemContentsState.Incomplete, media.ContentsState);
        Assert.DoesNotContain(rows, row => row.Name.Contains("UNREGISTERED VERSION", StringComparison.OrdinalIgnoreCase));

        var folder = Assert.Single(rows, row => row.Name == "3D");
        Assert.Equal(CatalogItemKind.Folder, folder.Kind);
        Assert.Equal(media.Id, folder.ParentId);
        var file = Assert.Single(rows, row => row.Name == "prism_3d_0096.ply");
        Assert.Equal(1_287 * 1_024, file.Size);
        Assert.Equal(@"S:\3D\alpha_002\prism_3d_0096.ply", file.Properties[KnownPropertyKeys.FullName]);
        Assert.Equal("2016-04-04T07:24:00.0000000", file.Properties[KnownPropertyKeys.LastWriteTime]);
        Assert.Equal("alpha_002", Assert.Single(rows, row => row.Id == file.ParentId).Name);

        var unknownSize = Assert.Single(rows, row => row.Name == "ember_3d_0114.fbx");
        Assert.True(Assert.IsType<bool>(unknownSize.Properties["Report Size Censored"]));
        Assert.DoesNotContain("Report Size", unknownSize.Properties.Keys);

        var archive = Assert.Single(rows, row => row.Name == "sample_archive.zip");
        var member = Assert.Single(rows, row => row.ParentId == archive.Id);
        Assert.Equal("FILE", member.Name);
        Assert.True(Assert.IsType<bool>(member.Properties["IsArchive"]));
        Assert.DoesNotContain(KnownPropertyKeys.FullName, member.Properties.Keys);
    }

    [Fact]
    public async Task ReadAsync_HandlesQuotedFieldsAndMultipleDiskSections()
    {
        const string report = """
            "DISK"
            "Name: Disque; A"
            "Disk ID: 12"
            "Label: Été"

            "Name";"Size";"Type";"Modified";"Path"
            "semi; ""quote"".txt";"1.5 MB";"Text Document";"1/2/2026 9:17 PM";"X:\Répertoire\"
            "Répertoire";"UNREGISTERED VERSION";"File Folder";"1/2/2026 9:17 PM";"X:\"
            "Hidden type";"4 KB";"UNREGISTERED VERSION";"1/2/2026 9:17 PM";"X:\"
            "Child of hidden type";"4 KB";"Text Document";"1/2/2026 9:17 PM";"X:\Hidden type\"
            "UNREGISTERED VERSION";"4 KB";"File Folder";"1/2/2026 9:17 PM";"X:\"
            "Child of censored name";"4 KB";"Text Document";"1/2/2026 9:17 PM";"X:\UNREGISTERED VERSION\"

            "DISK"
            "Name: Disque B"
            "Disk ID: 13"
            "Name";"Size";"Type";"Modified";"Path"
            "Répertoire";"2 Bytes";"Text Document";"3/4/2026 12:00 AM";"X:\"
            """;
        using var workspace = new TestWorkspace();
        var path = workspace.GetPath("report.csv");
        await File.WriteAllTextAsync(path, report, CodePagesEncodingProvider.Instance.GetEncoding(1252)!);
        using var stream = File.OpenRead(path);
        Assert.True(plugin.CanHandleContent(stream));

        using var result = new InMemoryCatalogRepository();
        await plugin.ReadAsync(path, result);
        var rows = await result.Items.GetAll().ToListAsync();
        Assert.Equal(new SmartCdCatalogProCsvImportSummary(2, 7, 3, 3, 4), result.Properties["importSummary"]);
        var firstDisk = Assert.Single(rows, row => row.Name == "Disque; A");
        Assert.Equal("Été", firstDisk.Properties[KnownPropertyKeys.VolumeLabel]);
        var folder = Assert.Single(rows, row => row.Kind == CatalogItemKind.Folder);
        Assert.Equal("Répertoire", folder.Name);
        Assert.Equal(firstDisk.Id, folder.ParentId);
        var file = Assert.Single(rows, row => row.ParentId == folder.Id);
        Assert.Equal("semi; \"quote\".txt", file.Name);
        Assert.Equal(1_572_864, file.Size);
        Assert.Equal("2026-01-02T21:17:00.0000000", file.Properties[KnownPropertyKeys.LastWriteTime]);
        var secondDisk = Assert.Single(rows, row => row.Name == "Disque B");
        Assert.Equal(2, Assert.Single(rows, row => row.ParentId == secondDisk.Id).Size);
    }

    [Fact]
    public async Task ReadAsync_RejectsAnUnrelatedCsv()
    {
        using var workspace = new TestWorkspace();
        var path = workspace.GetPath("unrelated.csv");
        await File.WriteAllTextAsync(path, "Name;Size;Type;Modified;Path\nexample;12 KB;text;;");
        using var stream = File.OpenRead(path);
        Assert.False(plugin.CanHandleContent(stream));
        await Assert.ThrowsAsync<SmartCdCatalogProInvalidCsvException>(
            async () => await plugin.ReadAsync(path, new InMemoryCatalogRepository()));
    }

    private static string FixturePath(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
}
