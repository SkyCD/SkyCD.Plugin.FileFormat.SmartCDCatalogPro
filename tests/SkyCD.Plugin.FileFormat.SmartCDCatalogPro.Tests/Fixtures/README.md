# Smart CD Catalog Pro 3.17 — genuine application output fixtures

## Provenance

- Creating application: **Smart CD Catalog Pro 3.17** (Windows, unregistered demo behaviour)
- Platform: Windows 11 x64
- Created: 2026-12-11
- Both outputs were produced through the application's own save/export commands with default
  settings. The demo was continued through its own control only; no registration bypass was used
  and no file was byte-edited after creation.
- Scanned source: a dedicated synthetic tree exposed as drive `S:`
  (4,861 files, 159 folders, ~830.6 MB, NTFS). Every file in that tree is a machine-generated
  placeholder; it contains no personal data and no third-party copyrighted media.

## Files

| File | Size | What it exercises |
| --- | --- | --- |
| `catalog.scdc` | 4,132,864 B | The native catalog — a password-protected Jet 4 database. |
| `skycd-export.csv` | 1,504,500 B | The demo's censored CSV report. |

## Observations useful to the reader

### The native `.scdc`

- Bytes `00 01 00 00` then the ASCII magic `Standard Jet DB` at offset 4, and the Jet version
  string `4.0` at offset `0x9C`. This is a **Jet 4 (Access 2000) MDB**, not a bespoke container.
- The database is **not censored** — the full catalog is inside it. The Jet database password for
  this family is the literal string `chpok`, so the reader must open it with that password before
  the tables are visible.
- Because the tree was scanned through a mapped drive, recorded paths are `S:\…`, not the
  underlying real path. Tests must not assert a `C:\` prefix from this fixture.

### The CSV report

- **Semicolon-delimited**, every field double-quoted, no BOM, Windows-1252. Column header row is:
  `"Name";"Size";"Type";"Modified";"Path"`
- The file is **not** a bare table. It opens with a per-disk header block consisting of the disk marker and nine metadata lines,
  followed by one blank line, then the column header, then 14,742 data rows:
  `"DISK"`, `Category: Others`, `Name: Disk S:`, `Label: `, `Disk ID: 1`, `Disk #: `,
  `Disk type: Hard disk`, `Folders: 159`, `Files: 4,861`, `Data size: 850,530 KB`.
  A naive CSV parse treats line 0 as the header and produces one garbage column.
- Sizes are **human-formatted with thousands separators inside quoted fields**
  (`"26,974 KB"`, `"850,530 KB"`), so a numeric parser must strip both the unit and the comma.
- Dates are US-format with no leading zeros: `12/11/2026 7:06 AM`.
- The demo replaced values with `UNREGISTERED VERSION` in 2,465 names, 2,426 sizes, and
  2,477 types. There are 6,193 distinct affected rows because a row may have more than one
  censored field.

## Archive hierarchy

The native catalog records 4,861 physical files and 159 physical folders on the mapped drive.
It also records 9,722 archive members. An archive file can own a path flagged `IsArchive` through
`Elements.IDPATHSELF`. The plugin preserves these links, and the tests check both the physical
entries and recorded archive members. The native reader rejects the CSV even when its filename ends in `.scdc`. The dedicated CSV
reader recognizes the report and imports 2,804 entries whose name, type, and lineage are known.
