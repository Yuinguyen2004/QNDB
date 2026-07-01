# US-010 Minimal Import Batch Summary Counts

## Status

implemented

## Lane

normal

## Product Contract

The app can refresh minimal summary counts on an import batch from staged rows, data quality issues, and pending conflicts.

## Relevant Product Docs

- `DB_SCHEMA_v0.2.md`
- `SPEC_v0.3.md`

## Acceptance Criteria

- `import_batch.total_rows` equals staged row count for the batch.
- `import_batch.warning_rows` counts distinct rows with warning data quality issues.
- `import_batch.error_rows` counts distinct rows with error data quality issues.
- `import_batch.conflict_rows` counts distinct rows with pending conflicts.
- Re-running the summary refresh overwrites stale counts.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: import row, data quality issue, and import conflict counts.
- API: `ImportBatchSummaryRefresher`.
- Tables: existing `import_batch`, `import_row`, `data_quality_issue`, `import_conflict`.
- Domain rules: `success_rows` and `skipped_rows` stay out of scope until rows have durable commit outcome state.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-010 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | None beyond existing helpers. |
| Integration | SQLite summary refresh tests. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before import preview UI exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 44 tests.
- `scripts/bin/harness-cli story verify US-010` passed with `dotnet test ReserveForce.sln`.
