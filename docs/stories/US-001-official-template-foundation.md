# US-001 Official Template Foundation

## Status

implemented

## Lane

normal

## Product Contract

The app can recognize the official QNDB workbook, read its sheet/header/lookup structure without damaging formatting, and later export records back into the same template shape.

## Relevant Product Docs

- `docs/product/official-excel-template.md`
- `SPEC_v0.3.md`
- `DB_SCHEMA_v0.2.md`

## Acceptance Criteria

- Detect the official workbook by sheet names, sheet order, and template structure.
- Parse visible business sheet headers from rows 6 and 7.
- Preserve hidden lookup sheets and hidden helper/code columns.
- Extract validation-backed lookup categories from `DuLieuThamChieu` and `DataSelect`.
- Treat CCCD as optional and use workbook-local `STT` for row alignment when CCCD is empty.
- Export proof uses an output copy, not the source workbook.

## Design Notes

- Commands: template detection, template inventory, export template smoke check.
- Queries: none yet.
- API: not selected yet.
- Tables: `excel_template`, `excel_column_mapping`, `lookup_item`, `import_batch`, `import_row`.
- Domain rules: CCCD is not a primary key; STT is only workbook-local.
- UI surfaces: none for this foundation story.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-001 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | Header merge and CCCD/STT matching rules. |
| Integration | Inspect `QNDB_đợt_2_final.xlsx` and produce deterministic sheet/column mapping. |
| E2E | Later: import preview and export copy workflow. |
| Platform | LibreOffice openability; Windows smoke check later. |
| Release | Not required before implementation exists. |

## Harness Delta

Registered as the first normal-lane product story.

## Evidence

- Initial read-only inspection confirmed 11 sheets, hidden lookup sheets, merged headers, hidden helper columns, and validation ranges.
- `dotnet test ReserveForce.sln` passed 4 tests for official template detection, sheet contract, hidden lookup sheets, hidden columns, validation ranges, and STT/CCCD alignment.
- `dotnet test ReserveForce.sln` passed 6 tests after adding row 6/7 column header extraction for sheets 1, 4, and 5.
- `dotnet test ReserveForce.sln` passed 8 tests after adding required, hidden-column, and first-data-row list-validation metadata to headers.
- `dotnet test ReserveForce.sln` passed 9 tests after resolving validation range formulas into hidden-sheet lookup values.
- `dotnet test ReserveForce.sln` passed 10 tests after reading adjacent code values for validation lookup names.
- `dotnet test ReserveForce.sln` passed 12 tests after adding safe template copy checks, including source hash preservation and no-overwrite default.
- LibreOffice 24.2.7.2 headless conversion of a copied template passed smoke checks for sheet order, hidden lookup sheets, and merged headers.
- `scripts/bin/harness-cli story verify US-001` passed with `dotnet test ReserveForce.sln`.
