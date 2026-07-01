# US-009 Minimal Missing Full Name Scan

## Status

implemented

## Lane

normal

## Product Contract

The app flags staged sheet `1.Thông tin chung` rows that have no usable `full_name_raw` before minimal import commit.

## Relevant Product Docs

- `SPEC_v0.3.md`
- `DB_SCHEMA_v0.2.md`

## Acceptance Criteria

- Missing or blank `full_name_raw` in sheet `1.Thông tin chung` creates `ERROR / MISSING_FULL_NAME`.
- Rows with missing full name are skipped by the existing minimal committer because they have `ERROR` issues.
- Existing CCCD missing, invalid, and duplicate scan behavior remains unchanged.
- Non-sheet-1 rows are not checked for full name in this slice.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: data quality issue counts and commit counts.
- API: `StagedCccdQualityScanner`.
- Tables: existing `data_quality_issue`.
- Domain rules: full name is required for `quan_nhan`; only sheet 1 creates personnel in current minimal commit.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-009 --unit 1 --integration 1 --e2e 0 --platform 0`.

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

- `dotnet test ReserveForce.sln` passed 42 tests.
- `scripts/bin/harness-cli story verify US-009` passed with `dotnet test ReserveForce.sln`.
