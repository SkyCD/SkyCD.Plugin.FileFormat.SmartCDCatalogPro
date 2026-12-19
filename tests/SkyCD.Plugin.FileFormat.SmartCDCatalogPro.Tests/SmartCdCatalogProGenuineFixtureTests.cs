using System;
using SkyCD.SDK.Models;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Exceptions;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Properties;
using Xunit;

namespace SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests;

public sealed class SmartCdCatalogProGenuineFixtureTests
{
    private readonly SmartCdCatalogProPlugin plugin = new(TestTemporaryFiles.Instance, new RecordingTranslationService());

    [Theory]
    [InlineData("catalog.scdc", "catalog.scdc", true)]
    [InlineData("catalog.scdc", null, true)]
    [InlineData("catalog.scdc", "catalog.bin", true)]
    [InlineData("skycd-export.csv", "skycd-export.csv", false)]
    [InlineData("skycd-export.csv", "catalog.scdc", false)]
    public void CanHandleContent_RecognizesOnlyTheNativeCatalog(string fixtureName, string? fileName, bool expected)
    {
        using var stream = File.OpenRead(FixturePath(fixtureName));
        stream.Position = 10;

        Assert.Equal(expected, plugin.CanHandleContent(stream, fileName));
        Assert.Equal(10, stream.Position);
    }

    [Fact]
    public async Task ReadAsync_ImportsTheCatalogFromTheMappedDrive()
    {
        var document = await SmartCdCatalogProFixture.ReadReportAsync(plugin, FixturePath("catalog.scdc"));

        var media = Assert.Single(document.Rows, row => row.Kind == CatalogItemKind.Media);
        Assert.Equal("media:scdc:1", media.Id);
        Assert.Equal(1, document.Summary.MediaRootCount);
        Assert.Equal(159, document.Summary.FolderCount);
        Assert.Equal(14_583, document.Summary.FileCount);
        var entries = document.Rows.Where(row => row.Kind is CatalogItemKind.Folder or CatalogItemKind.File).ToArray();
        var physicalEntries = entries.Where(row => row.Properties.ContainsKey(KnownPropertyKeys.FullName)).ToArray();
        Assert.Equal(159, physicalEntries.Count(row => row.Kind == CatalogItemKind.Folder));
        Assert.Equal(4_861, physicalEntries.Count(row => row.Kind == CatalogItemKind.File));
        Assert.All(physicalEntries, row =>
            Assert.StartsWith(@"S:\", Assert.IsType<string>(row.Properties[KnownPropertyKeys.FullName]), StringComparison.Ordinal));

        var archive = Assert.Single(entries, row => row.Id == "file:scdc:1:3");
        Assert.Equal("atlas_3d_0099.glb", archive.Name);
        Assert.Equal(9_307, archive.Size);
        Assert.Equal(2, archive.ChildrenCount);
        Assert.Equal(@"S:\3D\alpha_002\atlas_3d_0099.glb", archive.Properties[KnownPropertyKeys.FullName]);

        var members = entries.Where(row => row.ParentId == archive.Id).ToArray();
        Assert.Equal(new[] { "FOLDER", "FILE" }, members.Select(row => row.Name));
        Assert.All(members, member =>
        {
            Assert.True(Assert.IsType<bool>(member.Properties["IsArchive"]));
            Assert.DoesNotContain(KnownPropertyKeys.FullName, member.Properties.Keys);
        });
    }

    [Fact]
    public Task ReadAsync_RejectsTheCsvReport()
    {
        return Assert.ThrowsAsync<SmartCdCatalogProInvalidJetHeaderException>(() =>
            SmartCdCatalogProFixture.ReadReportAsync(plugin, FixturePath("skycd-export.csv")));
    }

    private static string FixturePath(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
}
