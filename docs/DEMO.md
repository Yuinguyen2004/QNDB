# Windows Pilot Package

## Scope

This package demonstrates the .NET desktop product only. OCR is a separate
Python lab under `tools/ocr-paddle`; it is not packaged, not invoked by the app
or CLI, and has no product import/write path.

## Build Package

```bash
scripts/demo-package.sh
```

Output:

```text
dist/qndb-pilot-win-x64/
```

The package includes the Windows app, CLI, `training/qndb-pilot-fake.xlsx`, `README-pilot.txt`, and `manifest.txt`.

## Demo Flow

1. Run `ReserveForce.App.exe`.
2. Choose a local SQLite database path under `data`.
3. Enter a user-chosen passphrase every time the database is opened.
4. For official-template import, set `File nhập template` to `training/qndb-pilot-fake.xlsx`, review the workbook, then use `Commit template` when ready.
5. For legacy workbook import, set `File khác mẫu`, run column detection/mapping, import the draft rows, then use `Commit khác mẫu` when ready.
6. For export, set `Template xuất` to an official template workbook and `File xuất` to the output copy.
7. Review aggregate counts, issue counts, personnel list/search, edit, soft delete/restore, backup, restore, and export.

## CLI Smoke

These commands use a placeholder passphrase for package smoke/dev checks. For real unit data, prefer the desktop app and avoid putting the real passphrase in shared shell history or logs.

```powershell
.\ReserveForce.Cli.exe import --workbook training\qndb-pilot-fake.xlsx --database data\qndb-pilot.db --passphrase <passphrase> --review-only
.\ReserveForce.Cli.exe people --database data\qndb-pilot.db --passphrase <passphrase> --limit 1
.\ReserveForce.Cli.exe backup --database data\qndb-pilot.db --passphrase <passphrase>
.\ReserveForce.Cli.exe backups --database data\qndb-pilot.db --passphrase <passphrase>
```

The `people` output should show full name, masked CCCD, and created date only. Full CCCD must not appear.
The `backups` output should end each valid backup row with `OK`. `HASH_MISMATCH` means the backup file no longer matches its stored hash.

The fake workbook intentionally contains review warnings, errors, duplicate CCCD rows, and conflict/update candidates. Do not package the real official workbook.
