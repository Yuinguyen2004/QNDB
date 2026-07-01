# US-004 Minimal Staged CCCD Quality Scan

## Status

implemented

## Lane

normal

## Product Contract

The app can scan staged import rows for the first deterministic data quality rules without writing final personnel records.

## Relevant Product Docs

- `DB_SCHEMA_v0.2.md`
- `SPEC_v0.3.md`

## Acceptance Criteria

- Scan `import_row` records for one import batch.
- Missing CCCD creates `WARNING / MISSING_CCCD`.
- Present CCCD with normalized length not equal to 12 creates `ERROR / INVALID_CCCD`.
- Valid 12-digit CCCD creates no issue.
- Re-scanning a batch clears old issues for that batch before inserting current issues.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: staged data quality issue counts.
- API: `StagedCccdQualityScanner`.
- Tables: minimal `data_quality_issue`.
- Domain rules: this scans staging only; no `quan_nhan` write.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-004 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | None beyond scanner branch tests backed by SQLite rows. |
| Integration | SQLite issue creation/idempotency tests. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before dashboard/reporting exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 25 tests, including staged CCCD missing warning, invalid CCCD error, valid CCCD no-issue behavior, and batch issue idempotency.
- `scripts/bin/harness-cli story verify US-004` passed with `dotnet test ReserveForce.sln`.
