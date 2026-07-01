# US-003 Minimal Import Staging

## Status

implemented

## Lane

normal

## Product Contract

The app can stage rows from the official workbook into import tables without writing to final personnel records.

## Relevant Product Docs

- `docs/product/official-excel-template.md`
- `DB_SCHEMA_v0.2.md`
- `SPEC_v0.3.md`

## Acceptance Criteria

- Create one `import_batch` for a staged workbook.
- Stage rows from sheets 1, 4, and 5.
- Store `sheet_name`, `row_number`, `stt`, `citizen_id_normalized`, and `raw_json`.
- Empty CCCD stages as null.
- Staging does not insert or update `quan_nhan`.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: import staging counts only.
- API: `OfficialTemplateStager`.
- Tables: minimal `import_batch`, `import_row`.
- Domain rules: staging is not final import; no personnel write.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-003 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | None beyond existing normalization helper. |
| Integration | SQLite staging tests against the official workbook. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before import review workflow exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 21 tests, including staging one batch, 299 rows each from sheets 1/4/5, null CCCD preservation, and no `quan_nhan` writes.
- `scripts/bin/harness-cli story verify US-003` passed with `dotnet test ReserveForce.sln`.
