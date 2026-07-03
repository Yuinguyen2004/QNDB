# Design

## Domain Model

Reuse `ImportBatch`, `ImportRow`, `DataQualityIssue`, and `ImportConflict`.

## Application Flow

`StageForReviewAsync` stages, scans, detects conflicts, refreshes counts, and leaves the batch `PENDING`. `CommitReviewedAsync` creates a `BEFORE_IMPORT` backup, commits eligible rows, refreshes counts, and writes the existing import audit.

## Interface Contract

CLI:

- `import --workbook <file.xlsx> --review-only`
- `commit --batch-id <id> --confirm`

## Data Model

No schema changes.

## UI / Platform Impact

The CLI path proves the workflow before the Avalonia review screen is built.

## Observability

Commit writes `BACKUP_CREATED` and `IMPORT_COMMITTED` audit rows through existing services.

## Alternatives Considered

1. Change `import` to always review-only. Rejected for this slice to avoid breaking existing demo package behavior before UI/docs are refreshed.
