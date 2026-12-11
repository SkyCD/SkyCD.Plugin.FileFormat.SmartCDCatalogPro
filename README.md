# Smart CD Catalog PRO plugin for SkyCD

Import Smart CD Catalog PRO catalogs (.scdc) and semicolon-delimited reports (.csv).

[Visit the Smart CD Catalog PRO project](https://www.smartcdcatalog.com/).

## Install and use

Open the plugin marketplace in SkyCD 3 Options, search for **Smart CD Catalog PRO**, and install
the plugin. Select the catalog or report you want to import in SkyCD.

### CSV reports

Each disk block becomes a media record with the exported disk metadata. The importer recognizes
the disk block and table header. It understands US-style modification dates, reported sizes
with thousands separators, and Windows-1252 or UTF-8 text. File sizes in the native catalog
are more precise than the rounded sizes displayed in reports.

The demo can replace a row's name, size, or type with `UNREGISTERED VERSION`. Rows whose name
or type is censored are skipped, along with rows whose parent cannot be identified uniquely.
When only the size is censored, the row is retained with a `Report Size Censored` property.
SkyCD's size field uses zero for unavailable sizes. Media records with skipped rows are marked
incomplete and carry both the count of rows with censored fields and the count of skipped rows.
The two counts can overlap. Use the native catalog when you need the full tree.

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests/SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests.csproj -c Release

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.
