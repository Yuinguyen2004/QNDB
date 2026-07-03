# Windows Pilot Package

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
2. Choose `training/qndb-pilot-fake.xlsx`.
3. Choose a local SQLite database path under `data`.
4. Enter a user-chosen passphrase every time the database is opened.
5. Review the workbook before commit.
6. Commit the reviewed batch when ready.
7. Review aggregate counts, issue counts, personnel list/search, edit, soft delete/restore, backup, restore, and export.

## CLI Smoke

```powershell
.\ReserveForce.Cli.exe import --workbook training\qndb-pilot-fake.xlsx --database data\qndb-pilot.db --passphrase <passphrase> --review-only
.\ReserveForce.Cli.exe people --database data\qndb-pilot.db --passphrase <passphrase> --limit 1
.\ReserveForce.Cli.exe backup --database data\qndb-pilot.db --passphrase <passphrase>
.\ReserveForce.Cli.exe backups --database data\qndb-pilot.db --passphrase <passphrase>
```

The `people` output should show full name, masked CCCD, and created date only. Full CCCD must not appear.
The `backups` output should end each valid backup row with `OK`. `HASH_MISMATCH` means the backup file no longer matches its stored hash.

The fake workbook intentionally contains review warnings, errors, duplicate CCCD rows, and conflict/update candidates. Do not package the real official workbook.
