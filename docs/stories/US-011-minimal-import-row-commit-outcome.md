# US-011 Minimal Import Row Commit Outcome

## Status

implemented

## Lane

normal

## Product Contract

The app records a durable commit outcome for each minimal sheet-1 import row that the committer processes.

## Relevant Product Docs

- `SPEC_v0.3.md`
- `DB_SCHEMA_v0.2.md`
- `docs/stories/US-010-minimal-import-batch-summary-counts.md`

## Acceptance Criteria

- Created sheet-1 rows are marked `CREATED`.
- Rows skipped because of error issues are marked `SKIPPED_ERROR`.
- Rows skipped because of blocking conflicts are marked `SKIPPED_CONFLICT`.
- Rows with an existing commit outcome are not processed again.
- Batch summary refresh can count `success_rows` and `skipped_rows` from row outcomes.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: import row outcome and import batch count checks.
- API: existing `MinimalImportCommitter` and `ImportBatchSummaryRefresher`.
- Tables: minimal extension of `import_row` and `import_batch`.
- Domain rules: row outcome is commit result, not the schema `action` intent field.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-011 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | None beyond existing helpers. |
| Integration | SQLite commit outcome and summary tests. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before import preview UI exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 45 tests.
- `scripts/bin/harness-cli story verify US-011` passed with `dotnet test ReserveForce.sln`.
