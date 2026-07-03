# US-066 Flexible Excel Intake

## Status

implemented

## Lane

normal

## Product Contract

QNDB users can import a legacy Excel workbook whose columns do not match the official QNDB template. The app detects the likely sheet/header/mapping, lets the user correct mapped columns and edit important draft fields, stages the rows for review, warns on missing CCCD, detects soft duplicates by name, birth year/date, and current address, and then commits through the existing backup/audit/import path.

PDF/OCR intake and Windows packaging are out of scope for this story.

The UI keeps this path separate from the official-template path: `File nhập template` is for official workbooks, `File khác mẫu` is for legacy workbooks, `Template xuất` is the official workbook used as the export base, and `File xuất` is the output copy.

## Relevant Product Docs

- `docs/product/official-excel-template.md`
- `tasks/todo.md`

## Acceptance Criteria

- User can run `Nhập Excel khác mẫu` from Avalonia, choose the first visible sheet by default, and correct sheet/column mapping before staging.
- Draft rows expose editable name, CCCD, birth, current address, phone, rank, title, and former unit fields.
- Missing CCCD creates a warning, not a hard error; invalid non-empty CCCD remains an error.
- Rows missing full name are blocked.
- Missing-CCCD rows can commit only after the user confirms warnings were reviewed.
- Missing-CCCD soft duplicates are detected with normalized name, birth, and current address; pending duplicates block commit until the user chooses create-new or skip.
- Legacy source columns are preserved in `source_raw_json` and shown under selected-person source information.
- Personnel list supports a missing-CCCD filter.
- Export still writes missing-CCCD rows with empty CCCD cells and warns the user.
- Legacy export writes fields that have official sheet-1 targets: birth, current address detail, rank, title, and former unit. Phone numbers remain preserved in source metadata because sheet 1 has no phone column.

## Design Notes

- Commands: Avalonia `AnalyzeLegacyExcel`, `LoadLegacyRows`, `StageLegacyExcel`, `ResolveLegacySoftDuplicatesAsCreateNew`, and `ResolveLegacySoftDuplicatesAsSkip`.
- Queries: `PersonnelListQuery` accepts a missing-CCCD filter while keeping the previous overload for CLI compatibility.
- Tables: no new tables; legacy rows reuse `import_batch`, `import_row`, `data_quality_issue`, `import_conflict`, and `quan_nhan.source_raw_json`.
- Domain rules: `CREATE_NEW` resolves soft duplicate conflicts without auto-merging; CCCD remains nullable but must be 12 digits when present.
- UI surfaces: separate official and legacy Excel paths, one Avalonia card for legacy Excel mapping/review, checkbox to confirm warning review, `Commit template` for official batches, `Commit khác mẫu` for legacy batches, and buttons for soft duplicate resolution.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Legacy Excel analysis/staging/soft duplicate tests. |
| Integration | ViewModel tests for warning confirmation, missing-CCCD filter, and export warning. |
| E2E | Full `dotnet test ReserveForce.sln`. |
| Platform | Avalonia launch smoke. |
| Release | Skipped by scope; no Windows package for this story. |

## Harness Delta

No harness behavior changes.

## Evidence

- `dotnet test ReserveForce.sln --filter "FullyQualifiedName~ShowcaseCliTests|FullyQualifiedName~DatabaseSchemaMigratorTests|FullyQualifiedName~LegacyExcelIntakeServiceTests|FullyQualifiedName~OfficialTemplateExporterTests|FullyQualifiedName~MainWindowViewModelTests"` passed: 60 tests after follow-up hardening.
- Sample workbook smoke passed for `/home/nguyenthanhhuy/Documents/Phuong/Nhiêu lộc- DS Cán bộ về hưu trên địa bàn.xlsx`: sheet `1.DANH SÁCH TỔNG`, header row 4, 93 rows, name column 2, current address column 11, phone column 15.
- `dotnet test ReserveForce.sln` passed: 137 tests.
- `timeout 10s dotnet run --project src/ReserveForce.App/ReserveForce.App.csproj` produced no stderr and exited 124 after timeout as expected.
- Harness `security-scan` capability had no present provider, so security scan was skipped.
