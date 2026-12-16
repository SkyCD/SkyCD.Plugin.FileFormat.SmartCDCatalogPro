[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.SmartCDCatalogPro/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Smart CD Catalog PRO

This plugin lets SkyCD open the catalogs written by [Smart CD Catalog PRO](https://www.smartcdcatalog.com/),
a program for [Windows](https://www.microsoft.com/en-us/windows) that keeps an inventory of the
files on your discs, drives and folders. With it installed, a catalog appears in SkyCD as an
ordinary catalog: you can browse and search the discs, folders and files it recorded, and see the
details it stored, such as sizes, dates and comments, plus the track number and playing time of
audio files. Importing is read-only: SkyCD never changes the original file and cannot save this format
back. SkyCD also reads the text reports the program exports, which carry the same list in a simpler
form.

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

## Opening a catalog

Choose **File → Open…** (`Ctrl+O`) and pick a file, for example `catalog.scdc`. The file type list
gains **Smart CD Catalog PRO Catalog (\*.scdc)** for a catalog and
**Smart CD Catalog PRO Report (\*.csv)** for an exported report, and **All supported files** covers
both. SkyCD loads the file as a catalog. The plugin adds no settings page and no window of its own.

## What this plugin supports

From a catalog file:

- **Discs**: one entry per disc the program catalogued, named after the folder name, disc label or
  drive path it recorded, or `Disk 1` when it recorded none of those.
- **Folders and files** on those discs, with the names and sizes it recorded. A file the program
  renamed shows the new name, with the old one under `RealName` and `IsRenamed`. The contents of an
  archive sit under the archive and carry `IsArchive`.
- **Details on a disc**: `VolumeLabel`, `DriveType`, `DriveFormat`, `SerialNumber`,
  `ComputerName`, `FolderName`, `ScanDate` for the date the program scanned the disc,
  `CreationTime`, `LastAccessTime`, `LastWriteTime`, `TotalSize`, `TotalFreeSpace`, `Attributes`,
  `IsAudio`, `DiskNumber`, `DiskCase`, `Comment` and `Description`, plus the counts the program
  cached in `CachedFileCount`, `CachedFolderCount`, `CachedFileCountSelf`, `CachedFolderCountSelf`
  and `ScannedArchives`.
- **Details on a folder or file**: `ElementName`, `Comment`, `Description`, `Extension`,
  `CreationTime`, `LastAccessTime`, `LastWriteTime`, `Attributes`, `IsAudio`, `UnpackedSize`, the
  same cached counts, and `TrackNumber` and `Duration` for an audio track.
- **Categories, boxes and borrowers**: `Category`, `Box` and `Borrower` name where the disc sat,
  with the number under `CategoryId`, `BoxId` and `BorrowerId`. A disc that was lent out also
  carries `IsLent`, `LoanStart`, `LoanComment`, `LoanHistoryCount` and `LoanHistory`, one line per
  loan.
- **Password state**: a password-protected catalog only records that a password is set, in
  `AccessModeDefaultIsFull`, `AccessModeFullPasswordSet` and `AccessModeReadOnlyPasswordSet`.
- `SourceTable` and `SourceId` name the record the entry came from, which helps when you compare the
  import with the original program.

From an exported report:

- **Discs**: each `DISK` block in the report becomes a disc entry named after the report's `Name`
  line, carrying the disk metadata the report prints under `Report <name>` keys, plus `VolumeLabel`
  and `DriveType`.
- **Folders and files**: the rows below that block, with the size, type and modified date the report
  shows. A report writes sizes in units such as KB and MB, so the size is less exact than the one in
  a catalog file.
- **Demo reports**: reports written by the unregistered demo replace some names, sizes or types with
  `UNREGISTERED VERSION`. Rows whose name, type or path is censored are skipped, along with rows
  whose parent folder cannot be identified. When only the size is censored the row is kept with
  `Report Size Censored`, and the disc entry is marked incomplete with the counts in
  `Report Censored Rows` and `Report Skipped Rows`. Use a catalog file when you need the full tree.

Not supported:

- **Saving back**: SkyCD cannot write or export either format; the original file is never changed.
- **Passwords and contact details**: the catalog password itself is not imported, and neither are
  the borrower contact details.
- **Size limits**: a catalog file over 2 GiB or a report over 64 MiB is rejected.
- **Row limits**: a table over 5,000,000 rows, or a category, box or borrower table over 500,000
  rows, is reported as exceeding a supported row limit.
- **Broken records**: a duplicate record ID, a missing folder, a folder that contains itself, or a
  path claimed by two folders produces an error message instead of a half imported catalog.
- **Other files**: a file that is not a Smart CD Catalog PRO catalog, and a report the plugin does
  not recognise, are left alone.
- **Locked files**: SkyCD opens the catalog read-only, so it cannot read a file another program
  still holds locked. Close Smart CD Catalog PRO first.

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