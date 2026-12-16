[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Smart CD Catalog PRO

SkyCD reads the catalogs written by [Smart CD Catalog PRO](https://www.smartcdcatalog.com/), a
Windows program that keeps an inventory of the files on your discs, drives and folders. With this
plugin you can search and browse that inventory inside SkyCD instead of running the Windows
program. A catalog is stored as a Jet 4 database, the desktop database format that
[Access](https://www.microsoft.com/en-us/microsoft-365/access) 2000 used, and SkyCD opens it
directly, so no database engine and no Access installation is needed. SkyCD also reads the plain
text reports the program exports, which are text tables with the fields separated by semicolons.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Smart CD Catalog PRO" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.SmartCDCatalogPro.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/releases).
2. A `.nupkg` file is a ZIP archive. Extract it and copy the plugin files into a new folder under
   your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Usage

1. Close Smart CD Catalog PRO. The program keeps its catalog file open, and a file another program
   holds open cannot be read.
2. In SkyCD choose **File → Open...** and select the catalog file, for example `catalog.scdc`.
3. SkyCD copies the file into a private temporary copy, checks that it is a Smart CD Catalog PRO
   catalog, and imports one record per disc, folder and file. The original file is never modified.
4. Search or browse the imported records. A disc record carries the scan date, drive type, volume
   label and the recorded folder and file counts. A file record carries size, created, last
   accessed and modified dates, comment and description, and audio files also carry track number and
   playing time. Categories, boxes, borrowers and loan history appear when the catalog contains
   them.
5. To import a report instead, choose **File → Open...** and select the exported `.csv` file. Each
   disc block in the report becomes a disc record with the exported disk metadata, and the rows
   below it become folders and files.

Notes:

- Reports written by the unregistered demo replace some names, sizes or types with
  `UNREGISTERED VERSION`. Rows whose name or type is censored are skipped, along with rows whose
  parent folder cannot be identified. When only the size is censored the row is kept with a
  `Report Size Censored` property, and the disc record is marked incomplete together with the count
  of censored rows and the count of skipped rows. Use the native catalog when you need the full
  tree.
- File sizes in the native catalog are more precise than the rounded sizes shown in reports.
- The catalog passwords and the borrower contact details are not imported. SkyCD only records that
  a password is set.
- The plugin imports these files. It never writes them.

## Contributing

- Report bugs and request features through
  [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK. The plugin builds against the published `SkyCD.SDK`
  package, so a SkyCD checkout is not required, but restore needs access to the SkyCD GitHub
  Packages feed.
- Build and test:
  `dotnet test tests/SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests/SkyCD.Plugin.FileFormat.SmartCDCatalogPro.Tests.csproj -c Release`.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.