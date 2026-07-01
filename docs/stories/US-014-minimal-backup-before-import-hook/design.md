# Design

## Domain Model

Use a file-level SQLite backup as the minimal backup artifact. Backup type is implicitly `BEFORE_IMPORT` by placement in the import pipeline.

## Application Flow

`OfficialTemplateImportPipeline` runs:

1. Stage workbook rows.
2. Scan data quality.
3. Detect conflicts.
4. Create `.rfbackup`.
5. Commit minimal sheet-1 rows.
6. Refresh summary counts.

## Interface Contract

`OfficialTemplateImportPipeline` accepts an optional backup directory for tests and future callers. No UI or public API is added.

## Data Model

No new table. `backup_history` stays out of scope.

## UI / Platform Impact

None.

## Observability

Harness trace records validation. Product audit log stays out of scope.

## Alternatives Considered

1. `File.Copy` of the SQLite file: rejected because copying an open database can produce an inconsistent backup.
2. Backup history table now: rejected because restore/history UI is not present.
