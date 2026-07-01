# US-012 Minimal Imported Batch Status

## Status

implemented

## Lane

normal

## Product Contract

The app marks a minimal import batch as `IMPORTED` after all sheet `1.Thông tin chung` rows handled by the minimal committer have durable commit outcomes.

## Relevant Product Docs

- `DB_SCHEMA_v0.2.md`
- `SPEC_v0.3.md`
- `docs/stories/US-011-minimal-import-row-commit-outcome.md`

## Acceptance Criteria

- A batch with created sheet-1 rows becomes `IMPORTED`.
- A batch whose sheet-1 rows are skipped by error still becomes `IMPORTED` because commit processing finished.
- A batch whose sheet-1 rows are skipped by conflict still becomes `IMPORTED` because commit processing finished.
- Non-sheet-1 rows do not block minimal imported status in this slice.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: import batch status and row outcomes.
- API: existing `MinimalImportCommitter`.
- Tables: existing `import_batch` and `import_row`.
- Domain rules: schema status value is `IMPORTED`; audit log, backup, validation states, and cancellation stay out of scope.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-012 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | None beyond existing helpers. |
| Integration | SQLite commit status tests. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before import workflow UI exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 45 tests.
- `scripts/bin/harness-cli story verify US-012` passed with `dotnet test ReserveForce.sln`.
