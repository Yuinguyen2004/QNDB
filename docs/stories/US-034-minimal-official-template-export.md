# US-034 Minimal Official Template Export

## Status

implemented

## Lane

normal

## Product Contract

The app can export imported personnel into a new copy of the official Excel template while preserving the template structure enough for a customer showcase.

## Relevant Product Docs

- `SPEC_v0.3.md`
- `docs/product/official-excel-template.md`

## Acceptance Criteria

- Export never overwrites the source official template.
- Export writes a new `.xlsx` output file.
- Export preserves official sheet structure and hidden lookup sheet detection.
- Export fills the currently imported minimal fields on sheet `1.Thông tin chung`: STT, CCCD, and full name.
- Tests prove the output is still detected as the official template and the source workbook hash is unchanged.

## Evidence

- Added `OfficialTemplateExporter`.
- Export writes a new workbook copy and fills sheet `1.Thông tin chung` columns A, B, and F.
- Added UI export path and export action.
- Added CLI `export` command for smoke verification.
- Added exporter test proving output is still detected as the official template and source workbook hash is unchanged.
- CLI smoke import/export passed against the official workbook.
- LibreOffice headless conversion of the exported workbook passed.
- `dotnet test ReserveForce.sln --no-build` passed: 63 tests.
