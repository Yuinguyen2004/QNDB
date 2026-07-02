# MVP Demo

## Build Package

```bash
scripts/demo-package.sh
```

Output:

```text
dist/qndb-showcase/
```

The package includes `manifest.txt` with the build timestamp, packaged app/CLI artifacts, smoke commands, and expected backup integrity token `OK`.

## Demo Flow

1. Run `ReserveForce.App`.
2. Choose the official Excel workbook.
3. Choose a local SQLite database path.
4. Click `Nhập template`.
5. Review aggregate counts, import result details, backup history, and backup integrity.
6. Click `Tạo backup` to create a manual backup.
7. Select a backup, wait for restore preflight, check the confirmation box, then click `Phục hồi backup` only when demonstrating restore.
8. Export the official template copy if needed.

## CLI Smoke

```bash
dotnet run --project src/ReserveForce.Cli -- backup --database data/qndb-showcase.db
dotnet run --project src/ReserveForce.Cli -- backups --database data/qndb-showcase.db
dotnet run --project src/ReserveForce.Cli -- restore --database data/qndb-showcase.db --backup-id <id> --confirm
```

The `backups` output should end each valid backup row with `OK`. `HASH_MISMATCH` means the backup file no longer matches its stored hash.

The demo UI intentionally shows aggregate status only, not row-level personnel data from the official workbook.
