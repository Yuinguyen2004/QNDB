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
5. Review aggregate counts, import result details, the personnel list, selected read-only detail, and search by full name or last 4 CCCD digits.
6. Review backup history and backup integrity.
7. Click `Tạo backup` to create a manual backup.
8. Select a backup, wait for restore preflight, check the confirmation box, then click `Phục hồi backup` only when demonstrating restore.
9. Export the official template copy if needed.

## CLI Smoke

```bash
dotnet run --project src/ReserveForce.Cli -- import --workbook QNDB_đợt_2_final.xlsx --database data/qndb-showcase.db
dotnet run --project src/ReserveForce.Cli -- people --database data/qndb-showcase.db
dotnet run --project src/ReserveForce.Cli -- people --database data/qndb-showcase.db --limit 1
dotnet run --project src/ReserveForce.Cli -- people --database data/qndb-showcase.db --search missing
dotnet run --project src/ReserveForce.Cli -- backup --database data/qndb-showcase.db
dotnet run --project src/ReserveForce.Cli -- backups --database data/qndb-showcase.db
dotnet run --project src/ReserveForce.Cli -- restore --database data/qndb-showcase.db --backup-id <id> --confirm
```

The `people` output should show full name, masked CCCD, and created date only. Full CCCD must not appear.
Use `--limit <1-50>` to reduce the preview size; the default remains 50.
When no personnel match, `people` prints `Không có hồ sơ phù hợp.`.

The `backups` output should end each valid backup row with `OK`. `HASH_MISMATCH` means the backup file no longer matches its stored hash.

The demo UI shows a read-only personnel preview with masked CCCD. It does not support editing, deleting, pagination, or full CCCD display.
