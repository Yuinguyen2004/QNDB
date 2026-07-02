# Validation

Expected proof:

- Unit/integration: `BackupRestoreServiceTests` proves restored database has restored data, the `BEFORE_RESTORE` backup metadata, and `RESTORE_COMPLETED` audit.
- Full regression: `dotnet test ReserveForce.sln`.
- Harness: `scripts/bin/harness-cli story verify US-038`.

Evidence:

- Focused restore test failed before the fix because the before-restore metadata row was missing after restore.
- `BackupRestoreService` now re-records the `BEFORE_RESTORE` metadata row after SQLite restore when absent.
- `BackupRestoreService` now writes a `RESTORE_COMPLETED` audit row after restore.
- `dotnet test ReserveForce.sln` passed: 69 tests.
