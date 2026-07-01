# US-008 Minimal In-File CCCD Duplicate Scan

## Status

implemented

## Lane

normal

## Product Contract

The app flags duplicate valid CCCD values within staged sheet `1.Thông tin chung` before minimal import commit.

## Relevant Product Docs

- `SPEC_v0.3.md`
- `DB_SCHEMA_v0.2.md`

## Acceptance Criteria

- Duplicate valid 12-digit CCCD values in sheet `1.Thông tin chung` create `ERROR / DUPLICATE_CCCD`.
- Duplicate rows are skipped by the existing minimal committer because they have `ERROR` issues.
- Missing or invalid CCCD behavior remains unchanged.
- Cross-sheet repeated CCCD values are not treated as duplicates in this slice.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: data quality issue counts and commit counts.
- API: `StagedCccdQualityScanner`.
- Tables: existing `data_quality_issue`.
- Domain rules: duplicate scan is scoped to sheet 1 because only sheet 1 creates personnel in the current minimal commit.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-008 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | None beyond existing helpers. |
| Integration | SQLite quality scan and commit-skip tests. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before import review UI exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 39 tests.
- `scripts/bin/harness-cli story verify US-008` passed with `dotnet test ReserveForce.sln`.
