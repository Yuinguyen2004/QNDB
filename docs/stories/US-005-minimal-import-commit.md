# US-005 Minimal Import Commit

## Status

implemented

## Lane

normal

## Product Contract

The app can create minimal personnel records from staged official workbook rows without using CCCD as the primary key.

## Relevant Product Docs

- `DB_SCHEMA_v0.2.md`
- `SPEC_v0.3.md`

## Acceptance Criteria

- Commit only staged rows from sheet `1.Thông tin chung`.
- Skip rows with `ERROR` data quality issues.
- Allow rows with missing-CCCD warnings.
- Create `quan_nhan` with internal `id`, optional `citizen_id_normalized`, `full_name`, `full_name_normalized`, `created_at`, and `updated_at`.
- Do not update existing personnel or resolve conflicts.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: personnel count and inserted field checks.
- API: `MinimalImportCommitter`.
- Tables: `quan_nhan`, `import_row`, `data_quality_issue`.
- Domain rules: create-only; CCCD is not primary key.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-005 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | Existing normalization helper. |
| Integration | SQLite commit tests from staged rows. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before conflict review exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 30 tests, including create-only commit from sheet 1 staging, warning-row import, error-row skip, sheet filtering, and minimal full-name staging.
- `scripts/bin/harness-cli story verify US-005` passed with `dotnet test ReserveForce.sln`.
