# Smart CD Catalog PRO plugin for SkyCD

Import Smart CD Catalog PRO catalogs (.scdc).

[Visit the Smart CD Catalog PRO project](https://www.smartcdcatalog.com/).

## Install and use

Open the plugin marketplace in SkyCD 3 Options, search for **Smart CD Catalog PRO**, and install the plugin. Select the catalog or report you want to import in SkyCD. Use the original application to export a report if your catalog version needs one.

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests/SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) applies to code extracted from SkyCD. Bundled dependencies retain their own licenses.
