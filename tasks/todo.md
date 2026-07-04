# Todo

## Office-Friendly UI Redesign Plan

- [x] Make the first screen about personnel records, not import machinery.
- [x] Reorganize the Avalonia window into office-friendly work areas: records, import, export, backup/restore, and status.
- [x] Rename technical labels such as DB, passphrase, commit, OCR, and mapping into plain Vietnamese office language.
- [x] Keep the existing ViewModel and commands; only change layout, grouping, and copy unless a binding gap appears.
- [x] Preserve safety gates for import review, warning confirmation, backup restore confirmation, and encrypted database opening.
- [x] Verify with build/tests and an Avalonia launch smoke.

## Office-Friendly UI Redesign Review

- Reworked the Avalonia main window into an office-style tabbed layout that opens on `Hồ sơ`, with separate work areas for `Nhập dữ liệu`, `Xuất Excel`, `Sao lưu`, and `Theo dõi`.
- Replaced technical visible copy with office-friendly Vietnamese: `Tệp dữ liệu`, `Mật khẩu dữ liệu`, `Lưu lô`, `Đọc file scan/PDF/ảnh`, `Bản sao lưu`, and `Mẫu chính thức`.
- Kept existing bindings, commands, safety confirmations, import review gates, encrypted file opening, backup restore preflight, and warning acknowledgement behavior.
- Added ViewModel copy translation for status bar, batch status, restore summaries, and backup preflight messages so the redesigned UI does not surface raw terms like commit, OCR, database, or restore on the main workflow.
- Build passed: `dotnet build ReserveForce.sln` with 0 warnings and 0 errors.
- Full test suite passed: `dotnet test ReserveForce.sln --no-build` passed 147 tests.
- Avalonia smoke passed: `dotnet run --project src/ReserveForce.App/ReserveForce.App.csproj --no-build` opened successfully; visual screenshot saved at `/tmp/qndb-office-ui.png`.

## Manual Entry Panel Compactness Fix Review

- Fixed the `Thêm hoặc cập nhật hồ sơ` panel so the supplementary template fields use a capped internal `ListBox` instead of stretching the whole form.
- Removed star-height rows from the right-side record form to keep the panel closer to its content height.
- Build passed: `dotnet build ReserveForce.sln` with 0 warnings and 0 errors.
- Full test suite passed: `dotnet test ReserveForce.sln --no-build` passed 147 tests.
- Avalonia smoke passed: focused window screenshot saved at `/tmp/qndb-manual-panel-listbox.png`.

## Personnel List Own Scroll Review

- Kept the outer `ScrollViewer` for the `Hồ sơ` tab so the full page can still scroll when the right-side form is taller than the viewport.
- Added a capped internal `ListBox` height for `Danh sách quân nhân` so long personnel lists scroll inside the left card instead of stretching the page.
- Build passed: `dotnet build ReserveForce.sln` with 0 warnings and 0 errors.
- Avalonia smoke passed: focused window screenshot saved at `/tmp/qndb-page-and-list-scroll.png`.

## Local OCR Intake MVP Plan

- [x] Chốt scope MVP: local-only OCR, không gọi cloud.
- [x] Chốt đầu vào: PDF, PNG, JPG/JPEG; ưu tiên danh sách dạng bảng nhiều người.
- [x] Chốt engine: VietOCR + DeepDoc chạy local sidecar trên máy hiện tại trước khi đóng gói cho khách.
- [x] Chốt dữ liệu cần trích xuất: họ tên, CCCD nếu có, năm/ngày sinh, cấp bậc, chức vụ, đơn vị trước khi nghỉ hưu, địa chỉ hiện nay, số điện thoại.
- [x] Chốt review rule: OCR chỉ tạo draft rows/warnings; người dùng review/sửa trước khi commit; thiếu họ tên block, thiếu CCCD warning, CCCD sai format block hoặc để trống sau review.
- [x] Chốt handwriting: best-effort trong bảng/form có layout rõ; không cam kết chữ viết tay tự do trong MVP.
- [x] Chốt fallback: nếu không tách được bảng rõ, hiển thị text OCR theo trang để nhập/sửa thủ công trong review.
- [x] Chốt metadata: lưu source file/page/text/candidates/confidence/parser version trong source JSON; không lưu ảnh binary vào DB.
- [x] Chốt giới hạn MVP: 1 file/lần, tối đa 20 trang hoặc 200 dòng OCR; status text đơn giản.
- [x] Explore current import/review pipeline extension point.
- [x] Explore VietOCR + DeepDoc local sidecar setup and JSON contract.
- [x] Add synthetic PDF/image fixture generation for demo proof.
- [x] Implement C# sidecar invocation and OCR staging path.
- [x] Add Avalonia card for PDF/scan/image intake with status and source text.
- [x] Reuse existing review grid/edit/commit/export behavior.
- [x] Verify synthetic flow: choose file -> OCR -> review -> edit one field -> commit -> export.

## Local OCR Intake MVP Definition Of Done

- [x] Synthetic PDF/PNG/JPG runs through local sidecar without cloud calls.
- [x] OCR output appears as editable draft rows in the existing review grid.
- [x] At least one OCR field can be corrected before commit.
- [x] Commit writes reviewed rows to the encrypted DB through the existing review rules.
- [x] Export writes committed rows into the official template path.
- [x] OCR errors do not create pending batches and show a clear UI message.
- [x] OCR source text/candidate metadata is preserved for debug/audit.

## Local OCR Intake MVP Review

- Added `tools/ocr-sidecar/ocr_sidecar.py` as a local-only Python sidecar boundary with synthetic PNG/JPG/PDF fixture generation and a smoke command.
- Added C# OCR sidecar contract parsing, process invocation, draft-row mapping, OCR metadata preservation, and `OCR` import staging.
- Reused the existing editable review grid and review-before-commit flow; OCR rows stage into sheet `1.Thông tin chung`.
- Added Avalonia controls to select PDF/PNG/JPG/JPEG files, run OCR, stage OCR, commit OCR, and inspect OCR source text.
- Added tests for sidecar contract parsing, OCR staging metadata, synthetic file sidecar process flow, and ViewModel OCR review/commit behavior.
- Focused tests passed: `dotnet test ReserveForce.sln --filter "FullyQualifiedName~OcrSidecarContractTests|FullyQualifiedName~OcrIntakeServiceTests|FullyQualifiedName~OcrDemoFixtureTests|FullyQualifiedName~MainWindowViewModelTests"` passed 35 tests.
- Full suite passed: `dotnet test ReserveForce.sln` passed 147 tests.
- Avalonia launch smoke ran for 10 seconds with no stderr until timeout.
- Sidecar smoke passed: `python3 tools/ocr-sidecar/ocr_sidecar.py smoke` processed synthetic PDF, PNG, and JPG with 2 rows each.
- Sidecar doctor reports real-backend readiness explicitly and now passes on this machine with `.ocr-venv`, local VietOCR config/weights, local RAGFlow checkout, and DeepDoc ONNX models under `.ocr-backends`.
- Added `tools/ocr-sidecar/setup_backend.sh --download-models` to create a local `.ocr-venv`, install Torch CPU/VietOCR/DeepDoc OCR dependencies, and cache VietOCR plus DeepDoc model files without touching system Python.
- Added non-manifest OCR execution: PDFs try local `pdftotext -layout` first in auto mode, then scanned PDFs/images rasterize locally and use DeepDoc text detection plus VietOCR recognition; output preserves the same review-grid JSON contract.
- Real backend smoke passed on generated non-manifest PDF: sidecar returned `status=ok`, `source_kind=pdf-scan`, 1 page, 2 draft rows, CCCD for the second row, birth/rank/phone fields, and no errors.
- Remaining gap before customer calibration: run the same path against customer sample scans when they arrive and tune field heuristics for their layout/handwriting quality.

## P0-P2 Legacy Follow-up Fix Plan

- [x] Split official template import, legacy Excel import, export template, and export output paths in the UI.
- [x] Replace ambiguous UI commit buttons with source-specific `Commit template` and `Commit khác mẫu`.
- [x] Require CLI `--passphrase` before any database command opens or creates a database.
- [x] Fix pre-versioned database migration so old DBs get missing columns before being marked current.
- [x] Preserve legacy source metadata when editing a legacy-imported person.
- [x] Make legacy export fallback fill only blank official cells, not overwrite `sheet1_cells`.
- [x] Select the first visible sheet for legacy Excel analysis.
- [x] Display import source type in the latest-batch summary.
- [x] Refresh stale app/docs wording and add focused regression tests.

## P0-P2 Legacy Follow-up Fix Review

- UI now separates `File nhập template`, `File khác mẫu`, `Template xuất`, and `File xuất`.
- `Commit template` only commits pending `OFFICIAL_TEMPLATE` batches; `Commit khác mẫu` only commits pending `LEGACY_EXCEL` batches.
- CLI database commands now fail with exit code 2 when `--passphrase` is missing; `fake-workbook` remains DB-free.
- Pre-versioned DBs with missing schema metadata now run column migrations and create a before-migration backup before writing the current schema version.
- Legacy edit flow merges updated `sheet1_cells` into existing `source_raw_json`, preserving legacy cells, phone, source file/type, and other metadata.
- Legacy export writes official fields for legacy rows and does not let fallback values overwrite canonical `sheet1_cells`.
- Legacy analysis ignores hidden worksheets when choosing the default/fallback sheet.
- Focused tests passed: `dotnet test ReserveForce.sln --filter "FullyQualifiedName~ShowcaseCliTests|FullyQualifiedName~DatabaseSchemaMigratorTests|FullyQualifiedName~LegacyExcelIntakeServiceTests|FullyQualifiedName~OfficialTemplateExporterTests|FullyQualifiedName~MainWindowViewModelTests"` passed 60 tests.
- Full suite passed: `dotnet test ReserveForce.sln` passed 137 tests.
- Avalonia launch smoke ran for 10 seconds with no stderr until timeout.
- Security scan skipped because Harness has no present `security-scan` provider.
- Docs/package guidance now names the separated official import, legacy import, export template, export output, `Commit template`, and `Commit khác mẫu` paths.

## Legacy Excel Export Field Loss Plan

- [x] Confirm legacy import stores birth/address/phone/rank/title/former unit outside official `sheet1_cells`.
- [x] Inspect official sheet 1 columns before mapping legacy fields.
- [x] Export legacy fields that have official sheet 1 targets.
- [x] Add regression coverage for committed legacy source JSON export.
- [x] Run focused tests and full test suite.

## Legacy Excel Export Field Loss Review

- Root cause: legacy rows stored name/CCCD in `sheet1_cells`, but birth/address/rank/title/former unit lived only in `legacy_*` keys; exporter only wrote `sheet1_cells`.
- New legacy imports now store official export cells for birth E, current address detail AF, rank AS, title AU, and former unit AW.
- Exporter also writes those `legacy_*` fields as a fallback so already-imported legacy rows export more than STT/name.
- SĐT remains preserved in `source_raw_json`; official sheet 1 has no phone-number column to export into.
- Focused tests passed: `dotnet test ReserveForce.sln --filter "FullyQualifiedName~OfficialTemplateExporterTests|FullyQualifiedName~LegacyExcelIntakeServiceTests|FullyQualifiedName~MainWindowViewModelTests"` passed 32 tests.
- Full suite passed: `dotnet test ReserveForce.sln` passed 130 tests.

## Export Template Path Bug Plan

- [x] Trace export path usage after selecting a legacy Excel workbook.
- [x] Split the official export template path from the current import workbook path.
- [x] Add regression coverage for exporting after `WorkbookPath` points to a legacy workbook.
- [x] Run focused tests and full test suite.

## Export Template Path Bug Review

- Root cause: export reused `WorkbookPath`, so after selecting an Excel khác mẫu file the exporter tried to copy that legacy workbook as the official template.
- Added separate `ExportTemplatePath` and `Template xuất` picker; export now uses that path while imports continue to use `WorkbookPath`.
- Added regression coverage proving export succeeds when `WorkbookPath` is legacy and `ExportTemplatePath` is official.
- Focused tests passed: `dotnet test ReserveForce.sln --filter "FullyQualifiedName~MainWindowViewModelTests|FullyQualifiedName~OfficialTemplateExporterTests|FullyQualifiedName~LegacyExcelIntakeServiceTests"` passed 31 tests.
- Full suite passed: `dotnet test ReserveForce.sln` passed 129 tests.

## Legacy Excel Sheet Reselect Bug Plan

- [x] Reproduce the reported path from code: stale official sheet selection is passed when a different legacy workbook is analyzed.
- [x] Make legacy analysis ignore a requested sheet name that does not exist in the current workbook.
- [x] Add focused regression coverage.
- [x] Make the legacy Excel card show its import/commit actions clearly.
- [x] Run focused tests and full test suite.

## Legacy Excel Sheet Reselect Bug Review

- Root cause: `Dò cột` reused the previous `LegacySelectedSheet`; after switching from an official workbook to a legacy workbook, the stale sheet `1.Thông tin chung` was passed into analysis.
- `LegacyExcelIntakeService.Analyze` now falls back to the workbook's first sheet when the requested sheet does not exist in the current file.
- Added regression coverage for analyzing a legacy workbook while the previous official sheet name is still selected.
- Legacy Excel UI now labels the staging action as `Import khác mẫu` and also shows `Commit lô` inside the same card.
- Focused UI/import test passed: `dotnet test ReserveForce.sln --filter "FullyQualifiedName~LegacyExcelIntakeServiceTests|FullyQualifiedName~MainWindowViewModelTests"` passed 27 tests.
- Focused test passed: `dotnet test ReserveForce.sln --filter "FullyQualifiedName~LegacyExcelIntakeServiceTests"` passed 4 tests.
- Full suite passed: `dotnet test ReserveForce.sln` passed 128 tests.

## Flexible Excel Intake Plan

- [x] Record this as the next normal-lane story if implementation starts.
- [x] Add an `Nhập Excel khác mẫu` path for legacy workbooks that are not the official QNDB template.
- [x] Let the user choose a source workbook and sheet; default to the first visible sheet because many legacy files keep the total list there.
- [x] Detect the header row by scanning for likely labels such as `Họ và tên`, `Năm sinh`, `Cấp bậc`, `Chức vụ`, `Địa chỉ`, `Số điện thoại`, and `CCCD`.
- [x] Show a small column-mapping screen where app suggestions can be accepted or corrected.
- [x] Stage mapped rows into the existing import review flow before committing to `quan_nhan`.
- [x] Skip section/group rows such as rank headings and only stage rows that look like person records.
- [x] Warn on missing CCCD but allow commit after user confirmation; if CCCD is provided, it must still be valid 12-digit data.
- [x] Detect soft duplicate risk with `Họ tên + năm sinh + địa chỉ hiện nay` after light address normalization; never auto-merge missing-CCCD rows.
- [x] Let users edit important mapped fields in review: name, CCCD, birth year/date, current address, phone, rank, title, and former unit.
- [x] Block rows with missing full name or unreadable data; commit warning rows only after the user confirms warnings were reviewed.
- [x] Store missing-CCCD quality at the personnel level and add a `Thiếu CCCD` list filter.
- [x] Preserve unmapped legacy columns in `source_raw_json` so old workbook data is not lost.
- [x] Display preserved legacy columns under `Thông tin nguồn ngoài` without adding query/filter support for every legacy field in this phase.
- [x] Export missing-CCCD personnel with an empty CCCD cell and warn before export when such rows exist.
- [x] Reuse existing conflict, validation, audit, backup, and export behavior wherever possible.
- [x] Build the Avalonia UI path first; add CLI only if needed for a small verification smoke.
- [x] Verify with the real legacy sample workbook, focused tests, `dotnet test ReserveForce.sln`, and an Avalonia smoke; skip Windows packaging for this goal.

## Flexible Excel Intake Notes

- Sample workbook inspected: `/home/nguyenthanhhuy/Documents/Phuong/Nhiêu lộc- DS Cán bộ về hưu trên địa bàn.xlsx`.
- Sheet 1 is `1.DANH SÁCH TỔNG`, with the actual header at row 4.
- The sheet has 16 columns including `TT`, `Họ và tên`, `Năm sinh`, `Cấp bậc`, `Chức vụ`, `Đơn vị trước khi nghỉ hưu`, address fields, and `Số điện thoại`.
- The sample has about 93 person rows mixed with section heading rows like `Cấp Tướng`, `Đại tá`, and `Thượng tá`.
- The sample does not include CCCD, so the app should stage rows for review, warn clearly, and allow commit only after user confirmation.
- PDF/OCR intake remains a later phase; first ship legacy Excel intake because it reduces manual typing without adding OCR uncertainty.

## Flexible Excel Intake Review

- Added `LegacyExcelIntakeService` to analyze legacy workbooks, detect header rows, suggest column mappings, read editable draft rows, stage legacy rows into existing import tables, and preserve original columns in `source_raw_json`.
- Added soft duplicate detection for missing-CCCD rows using normalized `Họ tên + năm sinh + địa chỉ hiện nay`; pending soft duplicates block commit until resolved as create-new or skip.
- Added `CREATE_NEW` conflict resolution for soft duplicate rows without changing existing CCCD conflict behavior.
- Added Avalonia UI for `Nhập Excel khác mẫu`: sheet selection, mapping dropdowns, editable draft row grid, warning confirmation, and soft duplicate create-new/skip actions.
- Added missing-CCCD personnel filter and export warning for rows whose CCCD cell will be exported blank.
- Legacy source fields now appear in the selected-person detail under `Nguồn ngoài`.
- Sample workbook smoke passed: `1.DANH SÁCH TỔNG`, header row 4, 93 rows, name column 2, address column 11, phone column 15.
- Focused tests passed: 26 tests covering legacy intake and ViewModel behavior.
- `dotnet test ReserveForce.sln` passed: 127 tests.
- Avalonia launch smoke ran for 10 seconds with no stderr until timeout.
- Security scan skipped because Harness has no present `security-scan` provider.

## Manual Template Field Entry Plan

- [x] Reuse official sheet-1 header metadata to build manual extra fields from the selected workbook.
- [x] Save manual extra field values into `quan_nhan.source_raw_json` so export preserves them.
- [x] Keep full name and CCCD as core fields and avoid duplicating them in the extra-field editor.
- [x] Add focused ViewModel/service tests and run the app test suite.

## Manual Template Field Entry Review

- Added `Nạp cột` in the manual personnel editor to load visible sheet-1 template columns from the selected workbook.
- Added editable `Thông tin bổ sung theo template` fields while keeping `Họ tên` and `CCCD` as core fields.
- Manual create/update now stores extra values in `quan_nhan.source_raw_json`, which the existing exporter already writes back to the official template.
- Core columns STT, CCCD, and full name are excluded from the extra-field editor to avoid duplicate input.
- Focused ViewModel/service tests passed: 24 tests.
- `dotnet test ReserveForce.sln` passed: 121 tests.
- Avalonia launch smoke ran for 10 seconds with no stderr until timeout.

## Reopen Existing Database UX Plan

- [x] Persist the last selected database path without storing the passphrase.
- [x] Change the database picker to open an existing `.db` file.
- [x] Add focused ViewModel tests and verify the app test suite.

## Reopen Existing Database UX Review

- Avalonia now stores the most recent database path in local app data as plain path text only.
- Passphrase is not persisted and remains empty after restart.
- The database picker now opens an existing `.db` file instead of using a save-file picker.
- Renamed the UI button from `Chọn nơi lưu` to `Mở DB`.
- Focused `MainWindowViewModelTests` passed: 19 tests.
- `dotnet test ReserveForce.sln` passed: 119 tests.

## Clear Personnel Selection UX Plan

- [x] Add a UI action to clear the selected personnel record.
- [x] Reset edit/restore fields when selection is cleared.
- [x] Add focused ViewModel coverage and verify the UI/CLI test slice.

## Clear Personnel Selection UX Review

- Added `Bỏ chọn` in the selected-person detail header.
- `ClearSelectedPersonCommand` sets `SelectedPerson` back to null.
- Clearing selection resets name, CCCD, and restore ID so the editor returns to create mode.
- Focused `MainWindowViewModelTests` passed: 18 tests.
- `dotnet test ReserveForce.sln` passed: 118 tests.

## Manual Personnel Entry Check Plan

- [x] Find existing CLI and UI manual personnel entry paths.
- [x] Verify whether the paths create/update through shared validation and audit code.
- [x] Report whether the app is missing the feature or just missing discoverability.

## Manual Personnel Entry Check Review

- Manual entry is implemented in Avalonia: `Họ tên`, `CCCD`, `Lưu hồ sơ`, `Ẩn hồ sơ`, and `Khôi phục` controls live under `Danh sách quân nhân`.
- Manual entry is implemented in CLI through `person-create`, `person-update`, `person-delete`, and `person-restore`.
- Both surfaces route through `PersonnelCrudService`, which validates required full name, 12-digit CCCD, soft delete/restore, and audit records.
- Focused verification passed: `dotnet test ReserveForce.sln --filter "FullyQualifiedName~MainWindowViewModelTests|FullyQualifiedName~ShowcaseCliTests"` passed 34 tests.
- Product gap found: the app headline still says “MVP nhập template...” and the manual form is low on the page, so the feature is easy to miss.

## Startup Database Creation Fix Plan

- [x] Stop Avalonia startup from opening/creating the default database before passphrase entry.
- [x] Add regression coverage that refresh is disabled until passphrase is provided.
- [x] Verify with focused tests and full test suite.

## Startup Database Creation Fix Review

- Removed startup `RefreshAsync()` call that opened `data/qndb-showcase.db` with an empty passphrase.
- Added regression test that refresh stays disabled until a passphrase is provided.
- Verified launching the app with no `data/qndb-showcase.db` does not recreate the default DB.
- Focused `MainWindowViewModelTests` passed: 17 tests.
- `dotnet test ReserveForce.sln` passed: 117 tests.
- Avalonia launch smoke stayed running until timeout with no stderr.

## Template Field Coverage Plan

- [x] Inventory sheet/column fields from `QNDB_đợt_2_final.xlsx`.
- [x] Compare template fields against persisted `QuanNhan`, staging, export, and UI surfaces.
- [x] Implement the smallest useful fix for missing user-visible fields.
- [x] Verify with focused tests plus `dotnet test ReserveForce.sln`.

## Template Field Coverage Review

- `QNDB_đợt_2_final.xlsx` has 11 sheets; sheet 1 has 94 columns.
- Existing staging already stored sheet 1 cells in `import_row.raw_json`, but committed `quan_nhan` only kept CCCD and full name.
- Added `quan_nhan.source_raw_json` with schema version 3 migration.
- Import commit now copies the staged sheet 1 JSON into the personnel record.
- Export now writes stored `sheet1_cells` back into the official template copy before overriding current STT, CCCD, and full name.
- Avalonia selected-person detail now shows non-empty visible template fields read-only.
- Focused tests passed: 29 tests.
- `dotnet test ReserveForce.sln` passed: 116 tests.
- CLI smoke with `QNDB_đợt_2_final.xlsx` passed review, commit, export, field-count checks, and LibreOffice openability.

## Linux UI Database Usability Plan

- [x] Add a one-click fresh database path for the Avalonia app.
- [x] Keep the old `data/qndb-showcase.db` untouched.
- [x] Verify with `dotnet test ReserveForce.sln` and Avalonia launch smoke.

## Linux UI Database Usability Review

- Confirmed `data/qndb-showcase.db` is a plain SQLite database with 428 `quan_nhan` rows and no `deleted_at` column.
- Added `DB mới` to pick a fresh timestamped DB path without deleting the old database.
- `dotnet test ReserveForce.sln` passed: 113 tests.
- Avalonia launch smoke stayed running until timeout with no stderr.

## Linux UI Scroll Fix Plan

- [x] Make the Avalonia main window scroll vertically when content exceeds the viewport.
- [x] Verify with `dotnet test ReserveForce.sln`.
- [x] Verify the app launches without stderr.

## Linux UI Scroll Fix Review

- Wrapped the Avalonia main content in a vertical `ScrollViewer`.
- Changed the main content row from star height to auto height so lower controls remain reachable by page scroll.
- `dotnet test ReserveForce.sln` passed: 113 tests.
- Avalonia launch smoke stayed running until timeout with no stderr.

## Pilot Roadmap

- [x] US-053 Encrypted local database foundation: passphrase-required database open/create path, encrypted backup compatibility, no passphrase persistence, and hardening proof.
- [x] US-054 Minimal schema versioning: durable schema marker, migration runner, backup-before-migration, and old-db open test.
- [x] US-055 Sheet 1 full-column mapping: store all official sheet-1 columns, preserve unmapped values, and validate required/type/lookup rules from the template.
- [x] US-056 Import review gate: stage multiple imports, show row errors/warnings/conflicts before commit, and block silent skips.
- [x] US-057 Conflict update action: support `KEEP_EXISTING`, `UPDATE_FROM_IMPORT`, and `SKIP_IMPORT_ROW` with sheet-1 diff and audit.
- [x] US-058 Sheet 1 CRUD: create/read/update soft-delete/restore with template validation and audit.
- [x] US-059 Pilot UI happy path: create/open encrypted DB, import, review, commit, find/edit personnel, backup, restore, and export.
- [x] US-060 Restore hardening: restore app-created and external backup files through encrypted preflight and schema checks.
- [x] US-061 Fake pilot workbook: deterministic fake data for training, validation, duplicates, conflicts, invalid lookups, and export smoke.
- [x] US-062 Windows portable pilot package: app, CLI, fake workbook, manifest, smoke commands, and Vietnamese README.
- [x] US-063 Pilot exit validation: end-to-end Windows-targeted smoke, security scan where equipped, hardening checklist, and final Harness trace.

## Pilot Hardening Standard

Every pilot story must finish with `dotnet test`, Harness story verify/trace, CLI or Avalonia smoke when the story touches a user surface, privacy checks for CCCD/passphrase output, and backup/preflight proof for risky writes.

## US-063 Pilot Exit Validation Plan

- [x] Record high-risk Harness intake and story for pilot exit validation.
- [x] Add passphrase surface hardening for CLI/UI database open paths.
- [x] Run encrypted end-to-end CLI smoke with fake workbook.
- [x] Run package, export, privacy, openability, and test checks.
- [x] Complete requirement audit and record residual gaps.
- [x] Verify with Harness story verify and detailed trace.

## US-063 Pilot Exit Validation Review

- CLI and Avalonia now both expose passphrase surfaces; Avalonia database commands require a non-empty passphrase before execution.
- `dotnet test ReserveForce.sln` passed: 113 tests.
- `scripts/demo-package.sh` rebuilt the self-contained `win-x64` pilot package at `dist/qndb-pilot-win-x64`.
- Package checks confirmed manifest passphrase placeholders, PE32+ x64 app/CLI executables, and no real `QNDB_*.xlsx` or `*final*.xlsx` workbook in the package.
- Encrypted CLI E2E smoke passed using the packaged fake workbook: review, commit, masked people output, CRUD update/soft-delete/restore, manual backup, backup integrity `OK`, and export file creation.
- Privacy grep found no entered passphrase and no raw known CCCD values in E2E output or packaged docs.
- Avalonia launch smoke stayed running until timeout with no stderr.
- Packaged fake workbook has 11 sheets, hidden lookup sheets, and passed LibreOffice headless openability.
- `scripts/bin/harness-cli story verify US-063` passed with `scripts/demo-package.sh && dotnet test ReserveForce.sln`.
- Harness `security-scan` capability has no present provider in this environment, so no security scan was claimed.
- Residual platform gap: no Windows VM execution here; validation is Windows-targeted package inspection plus local source/package smoke.

## US-062 Windows Portable Pilot Package Plan

- [x] Record high-risk Harness intake and story for Windows portable pilot package.
- [x] Publish app and CLI into a `win-x64` pilot folder.
- [x] Include fake training workbook, manifest, and Vietnamese README.
- [x] Make smoke commands use fake workbook and masked/aggregate outputs.
- [x] Verify package build, package contents, privacy strings, and tests.
- [x] Record Harness story verify and trace.

## US-062 Windows Portable Pilot Package Review

- `scripts/demo-package.sh` now builds `dist/qndb-pilot-win-x64` by default.
- Package default is self-contained `win-x64`; `SELF_CONTAINED=false` remains available for smaller internal builds.
- Package includes `ReserveForce.App.exe`, `ReserveForce.Cli.exe`, `README-pilot.txt`, `manifest.txt`, and `training/qndb-pilot-fake.xlsx`.
- README and manifest use fake workbook smoke commands and state privacy expectations.
- Package content smoke confirmed Windows PE x64 app/CLI, self-contained runtime files, fake workbook with 11 sheets and hidden lookup sheets, and no real `QNDB_*.xlsx` workbook.
- Packaged fake workbook review-only smoke passed using the local CLI: 21 rows read, 9 warnings, 6 errors, aggregate-only output.
- `dotnet test ReserveForce.sln` passed: 111 tests.

## US-061 Fake Pilot Workbook Plan

- [x] Record high-risk Harness intake and story for fake pilot workbook.
- [x] Generate a fake workbook by copying the official template and clearing real data rows.
- [x] Write deterministic fake rows for valid, missing CCCD, invalid CCCD, duplicate CCCD, invalid lookup, missing full name, and conflict/update smoke.
- [x] Add CLI `fake-workbook --template <file.xlsx> --output <fake.xlsx>`.
- [x] Verify generated workbook remains an official template and imports through review.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, CLI smoke, privacy check, and openability smoke.

## US-061 Fake Pilot Workbook Review

- Added deterministic fake workbook generation that copies the official template, clears business-sheet data rows, and writes 7 fake rows to sheets 1, 4, and 5.
- Fake rows exercise valid import, missing CCCD warning, invalid CCCD error, duplicate CCCD error, invalid lookup warning, missing full name error, and conflict/update candidate.
- Added CLI `fake-workbook --template <template.xlsx> --output <fake.xlsx>`; it refuses overwrite and does not open/create the app database.
- Generated local artifact: `data/training/qndb-pilot-fake.xlsx` (ignored by git for sensitive/local data hygiene).
- `dotnet test ReserveForce.sln` passed: 111 tests.
- CLI review-only smoke on the fake workbook passed: 21 rows read, 9 warnings, 6 errors, 3 conflicts, no full CCCD/passphrase-like output.
- LibreOffice headless openability smoke passed.
- Workbook privacy check found 0 business data rows with values outside the fake rows.

## US-060 Restore Hardening Plan

- [x] Record high-risk Harness intake and story for restore hardening.
- [x] Add schema marker validation to restore preflight.
- [x] Register external backup files only after encrypted preflight passes.
- [x] Add CLI `restore --backup-file <path> --confirm`.
- [x] Verify before-restore backup and restore audit still happen.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, and CLI external restore smoke.
- [ ] Complete Codex Security diff scan after the setup workspace is started.

## US-060 Restore Hardening Review

- Restore preflight now rejects missing backup files, invalid SQLite/SQLCipher files, missing schema marker, and unsupported future schema versions.
- External backup files are registered as `EXTERNAL` only after preflight passes, then restored through the existing `BackupRestoreService`.
- Restore now preserves both the source backup metadata and the `BEFORE_RESTORE` metadata after SQLite replacement.
- CLI supports `restore --backup-file <file> --confirm` while still accepting `--backup-id`; exactly one restore source is required.
- `dotnet test ReserveForce.sln` passed: 107 tests.
- CLI external restore smoke passed and output did not expose full CCCD or passphrase-like text.
- Codex Security scan remains pending because no `security-scan` capability is present in Harness / setup still requires Start scan.

## US-059 Pilot UI Happy Path Plan

- [x] Record high-risk Harness intake and story for pilot UI happy path.
- [x] Add Avalonia review-only import command.
- [x] Add Avalonia commit latest pending reviewed batch command.
- [x] Add Avalonia core personnel create/update/soft-delete/restore controls.
- [x] Keep list/search masked and hide soft-deleted personnel.
- [x] Add ViewModel tests for review/commit and CRUD commands.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, and Avalonia launch smoke.
- [ ] Complete Codex Security diff scan after the setup workspace is started.

## US-059 Pilot UI Happy Path Review

- Existing single-window Avalonia surface now exposes review import, commit reviewed batch, personnel save/delete/restore, backup, restore, search, and export.
- Review-only import leaves a pending batch and no personnel writes; commit latest reviewed batch creates backup and commits.
- Personnel editor creates new records when none is selected and updates selected records; soft delete hides records from list, restore by ID shows them again.
- `dotnet test ReserveForce.sln` passed: 102 tests.
- Avalonia launch smoke stayed running until timeout with no stderr.
- Codex Security scan remains pending because the setup workspace requires Start scan.

## US-058 Sheet 1 CRUD Soft Delete Restore Plan

- [x] Record high-risk Harness intake and story for sheet 1 CRUD.
- [x] Add `deleted_at` soft-delete marker and schema version 2 migration.
- [x] Add core personnel create/update/soft-delete/restore service.
- [x] Write audit records for create, update, soft delete, and restore.
- [x] Hide soft-deleted personnel from list and export.
- [x] Add CLI `person-create`, `person-update`, `person-delete`, and `person-restore`.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, and CLI CRUD smoke.
- [ ] Complete Codex Security diff scan after the setup workspace is started.

## US-058 Sheet 1 CRUD Soft Delete Restore Review

- Added `QuanNhan.DeletedAt`; null means active, non-null means soft deleted.
- `DatabaseSchemaMigrator` current version is now 2 and adds `deleted_at` for version 1 databases after a `BEFORE_MIGRATION` backup.
- `PersonnelCrudService` validates full name and 12-digit CCCD, updates core sheet 1 fields, soft deletes, and restores.
- List/export paths exclude soft-deleted personnel.
- CLI CRUD smoke passed: create, update, delete hides from `people`, restore shows masked CCCD again, and audit records all four actions.
- `dotnet test ReserveForce.sln` passed: 100 tests.
- Codex Security scan remains pending because the setup workspace requires Start scan.

## US-057 Conflict Update Action Plan

- [x] Record high-risk Harness intake and story for conflict update action.
- [x] Allow `UPDATE_FROM_IMPORT` in the conflict resolver.
- [x] Update existing personnel full name from the staged sheet 1 row during commit.
- [x] Mark updated import rows as `UPDATED` and count them as successful rows.
- [x] Write `PERSON_UPDATED` audit with changed fields JSON.
- [x] Add CLI `resolve-conflict --conflict-id <id> --action <action>`.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, and CLI resolve/commit smoke.
- [ ] Complete Codex Security diff scan after the setup workspace is started.

## US-057 Conflict Update Action Review

- `KEEP_EXISTING` and `SKIP_IMPORT_ROW` still skip the incoming row.
- `UPDATE_FROM_IMPORT` updates the existing `QuanNhan` full name from staged sheet 1 data, preserves CCCD identity, and does not create a duplicate.
- Updated rows use commit outcome `UPDATED` and count toward `SuccessRows`.
- `PERSON_UPDATED` audit records old/new full name in `ChangedFieldsJson`.
- CLI smoke passed: resolve conflict as `UPDATE_FROM_IMPORT`, commit confirmed, row `UPDATED`, `success_rows = 1`, audit `PERSON_UPDATED`.
- `dotnet test ReserveForce.sln` passed: 94 tests.
- Codex Security scan remains pending because the setup workspace requires Start scan.

## US-056 Import Review Gate Plan

- [x] Record high-risk Harness intake and story for import review gate.
- [x] Split official template pipeline into review-only staging and reviewed commit.
- [x] Add CLI `import --review-only` to stage, scan, detect conflicts, summarize, and stop before personnel writes.
- [x] Add CLI `commit --batch-id <id> --confirm` to require explicit confirmation before backup and commit.
- [x] Add focused pipeline and CLI tests proving review-only does not write personnel.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, and CLI review/commit smoke.
- [ ] Complete Codex Security diff scan after the setup workspace is started.

## US-056 Import Review Gate Review

- `OfficialTemplateImportPipeline` now exposes `StageForReviewAsync` and `CommitReviewedAsync`.
- Review-only import leaves the batch `PENDING`, refreshes counts, and creates no personnel or backup.
- Confirmed commit creates `BEFORE_IMPORT` backup, commits eligible sheet 1 rows, refreshes counts, and writes import audit.
- CLI review/commit smoke passed: review read 897 rows with 585 warnings and 14 errors; confirmed commit created 285 personnel and one `BEFORE_IMPORT` backup.
- `dotnet test ReserveForce.sln` passed: 92 tests.
- Codex Security scan remains pending because the setup workspace requires Start scan.

## US-055 Sheet 1 Full-Column Mapping Plan

- [x] Record high-risk Harness intake and story for sheet 1 full-column mapping.
- [x] Extend sheet 1 staging raw JSON with all inspected columns.
- [x] Preserve existing top-level `full_name_raw` and `citizen_id_raw` fields.
- [x] Include header, hidden, required, validation formula, validation values, and cell value metadata.
- [x] Surface template required and lookup issues as warnings until the review gate exists.
- [x] Add focused official workbook and scanner tests.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, and CLI import smoke.

## US-055 Sheet 1 Full-Column Mapping Review

- Sheet 1 staged rows now include `sheet1_cells` for every inspected template column while keeping backward-compatible raw fields.
- Hidden columns and required column metadata are preserved in staging.
- Required and lookup mismatches create warning issues, avoiding a regression where the current auto-commit path would skip all official rows before US-056 adds the review gate.
- `dotnet test ReserveForce.sln` passed: 89 tests.
- CLI import smoke passed: 897 rows read, 285 created, 14 skipped, 585 warnings, 14 errors, no raw CCCD printed.
- Codex Security scan remains pending because the setup workspace requires Start scan.

## US-054 Minimal Schema Versioning Plan

- [x] Record high-risk Harness intake and story for schema versioning.
- [x] Add minimal schema metadata table and current version marker.
- [x] Add migration runner that creates/updates schema version.
- [x] Create `BEFORE_MIGRATION` backup before upgrading an older file-backed database.
- [x] Wire CLI and Avalonia database-open paths through the migration runner.
- [x] Add focused tests for new database versioning and old database backup-before-upgrade.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, and CLI status/schema smoke.
- [ ] Complete Codex Security diff scan after the setup workspace is started.

## US-054 Minimal Schema Versioning Review

- Added `DatabaseSchemaMigrator` with `schema_metadata` and `schema_version = 1`.
- Existing CLI and Avalonia database readiness now routes through the migrator instead of direct `EnsureCreatedAsync`.
- Older databases create a `BEFORE_MIGRATION` backup and existing `BACKUP_CREATED` audit before the version marker is upgraded.
- Tests prove new DB versioning and old DB backup-before-upgrade behavior.
- `dotnet test ReserveForce.sln` passed: 86 tests.
- CLI status/schema smoke created `schema_version|1` in a temp database.
- Codex Security scan remains pending because the setup workspace requires Start scan.

## US-053 Encrypted Local Database Foundation Plan

- [x] Record high-risk Harness intake and story for encrypted local database foundation.
- [x] Replace the default SQLite bundle with SQLCipher-backed SQLite.
- [x] Add shared SQLite DbContext/connection helper with optional passphrase.
- [x] Make encrypted backups inherit the current connection passphrase by default.
- [x] Add integration tests proving encrypted DB and backup require the passphrase.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, and CLI status smoke.
- [ ] Complete Codex Security diff scan after the setup workspace is started.

## US-053 Encrypted Local Database Foundation Review

- Added `ReserveForceDbContextOptions` as the single SQLite options/connection helper.
- Switched the data layer to `Microsoft.EntityFrameworkCore.Sqlite.Core` plus `SQLitePCLRaw.bundle_e_sqlcipher`.
- Encrypted backups now use the source connection passphrase unless an explicit backup passphrase is supplied.
- Tests prove encrypted databases and backups open with the correct passphrase and reject missing or wrong passphrases.
- `dotnet test ReserveForce.sln` passed: 84 tests.
- `scripts/bin/harness-cli story verify US-053` passed.
- CLI status smoke passed against a temp database.
- Codex Security diff-scan setup was opened, but timed out waiting for Start scan; rerun before treating US-053 hardening as fully closed.

## US-052 CLI People Count Header Plan

- [x] Record Harness intake and story for CLI people count header.
- [x] Print shown personnel count for non-empty `people` output.
- [x] Add focused CLI test for the count line with `--limit`.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, trace, and commit.

## US-052 CLI People Count Header Review

- CLI `people` now prints `Hiển thị <n> hồ sơ.` for non-empty output.
- The count reflects shown rows after search and limit.
- Empty output remains `Không có hồ sơ phù hợp.`.
- `dotnet test ReserveForce.sln` passed: 82 tests.
- Harness story verify US-052 passed.

## US-051 Demo Package CLI Limit Refresh Plan

- [x] Record Harness intake and story for CLI limit demo refresh.
- [x] Update demo docs and packaged README for `people --limit`.
- [x] Update manifest smoke commands for `people --limit`.
- [x] Verify package build and packaged CLI `people --search 1797 --limit 1` smoke.
- [x] Run Harness story verify, trace, and commit.

## US-051 Demo Package CLI Limit Refresh Review

- Demo docs and packaged README now include `people --limit 1`.
- Manifest includes the CLI limit smoke command.
- `scripts/demo-package.sh` passed.
- Packaged CLI `people --search 1797 --limit 1` smoke printed masked CCCD output and no 12-digit CCCD pattern.
- Harness story verify US-051 passed.

## US-050 CLI People Limit Plan

- [x] Record Harness intake and story for CLI people limit.
- [x] Add optional `--limit <n>` to CLI `people`.
- [x] Keep default at 50 and reject invalid limits outside `1..50`.
- [x] Add focused CLI tests for limit and invalid limit.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, trace, and commit.

## US-050 CLI People Limit Review

- CLI `people` now supports optional `--limit <n>`.
- Default remains 50 and invalid limits outside `1..50` return exit code 2.
- Search and masking behavior are unchanged.
- `dotnet test ReserveForce.sln` passed: 82 tests.
- Harness story verify US-050 passed.

## US-049 Demo Package CLI Search Refresh Plan

- [x] Record Harness intake and story for CLI search demo refresh.
- [x] Update demo docs and packaged README for `people --search`.
- [x] Update manifest smoke commands and expected empty-result message.
- [x] Verify package build and packaged CLI `people --search missing` smoke.
- [x] Run Harness story verify, trace, and commit.

## US-049 Demo Package CLI Search Refresh Review

- Demo docs and packaged README now include `people --search missing`.
- Manifest includes the CLI search smoke command and expected empty personnel token.
- `scripts/demo-package.sh` passed.
- Packaged CLI `people --search missing` smoke printed `Không có hồ sơ phù hợp.`.
- Harness story verify US-049 passed.

## US-048 Personnel Empty State Polish Plan

- [x] Record Harness intake and story for personnel empty states.
- [x] Add UI empty message for no personnel or no search matches.
- [x] Add CLI `people` empty message.
- [x] Add focused UI and CLI tests.
- [x] Verify with `dotnet test ReserveForce.sln`, app smoke, Harness story verify, trace, and commit.

## US-048 Personnel Empty State Polish Review

- Avalonia personnel list now shows `Không có hồ sơ phù hợp.` when empty or search has no matches.
- CLI `people` prints the same empty message after the header when no rows match.
- `dotnet test ReserveForce.sln` passed: 80 tests.
- Avalonia launch smoke stayed running until timeout with no stderr.
- Harness story verify US-048 passed.

## US-047 CLI People Search Plan

- [x] Record Harness intake and story for CLI people search.
- [x] Add optional `--search` to CLI `people`.
- [x] Reuse existing personnel query search and keep masked first-50 output.
- [x] Add focused CLI test.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, trace, and commit.

## US-047 CLI People Search Review

- CLI `people` now supports optional `--search <text-or-last4>`.
- Search reuses `PersonnelListQuery`, keeps the first-50 cap, and masks CCCD.
- `dotnet test ReserveForce.sln` passed: 77 tests.
- Harness story verify US-047 passed.

## US-046 Demo Package Personnel Preview Refresh Plan

- [x] Record Harness intake and story for demo package personnel preview refresh.
- [x] Update demo docs and packaged README for personnel list/search UI.
- [x] Add packaged CLI `people` smoke guidance to README and manifest.
- [x] Verify package build and packaged CLI `people` output is privacy-conscious.
- [x] Run Harness story verify, trace, and commit.

## US-046 Demo Package Personnel Preview Refresh Review

- Demo docs and packaged README now mention personnel list, selected detail, and name/last-4 CCCD search.
- Manifest includes packaged CLI `import` and `people` smoke commands plus the expected masked CCCD token.
- `scripts/demo-package.sh` passed.
- Packaged CLI import plus `people` smoke passed with masked CCCD output and no 12-digit CCCD pattern.
- Harness story verify US-046 passed.

## US-045 Personnel Name And Last-4 Search Plan

- [x] Record Harness intake and story for personnel search.
- [x] Add optional name/last-4 CCCD filtering to the existing personnel query.
- [x] Add Avalonia search box above the personnel list.
- [x] Add focused ViewModel/search tests.
- [x] Verify with `dotnet test ReserveForce.sln`, app smoke, Harness story verify, trace, and commit.

## US-045 Personnel Name And Last-4 Search Review

- Added Avalonia personnel search by case-insensitive full name or last four CCCD digits.
- Search results remain capped at 50 and keep CCCD masked.
- Selected detail clears when the selected person is filtered out.
- `dotnet test ReserveForce.sln` passed: 76 tests.
- Avalonia launch smoke stayed running until timeout with no stderr.
- Harness story verify US-045 passed.

## US-044 Personnel Detail Read-Only View Plan

- [x] Record Harness intake and story for personnel detail read-only view.
- [x] Bind personnel list selection in Avalonia.
- [x] Show selected person read-only details with masked CCCD.
- [x] Add focused ViewModel test.
- [x] Verify with `dotnet test ReserveForce.sln`, app smoke, Harness story verify, trace, and commit.

## US-044 Personnel Detail Read-Only View Review

- Avalonia personnel list selection now updates a read-only detail panel.
- Detail panel shows only full name, masked CCCD, and created date.
- `dotnet test ReserveForce.sln` passed: 74 tests.
- Avalonia launch smoke stayed running until timeout with no stderr.
- Harness story verify US-044 passed.

## US-043 Personnel List Read-Only UI Plan

- [x] Record Harness intake and story for personnel read-only listing.
- [x] Add a privacy-conscious first-50 personnel query with masked CCCD.
- [x] Show the first 50 imported personnel in Avalonia.
- [x] Add CLI `people` command with the same limited output.
- [x] Add focused UI/CLI tests.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, trace, and commit.

## US-043 Personnel List Read-Only UI Review

- Added a shared first-50 personnel query that masks CCCD to last four digits.
- Avalonia refresh now shows the read-only personnel preview.
- CLI `people` prints the same limited fields.
- `dotnet test ReserveForce.sln` passed: 73 tests.
- Avalonia launch smoke stayed running until timeout with no stderr.
- Harness story verify US-043 passed.

## US-042 Demo Release Manifest Plan

- [x] Record Harness intake and story for demo release manifest.
- [x] Generate `manifest.txt` in the demo package.
- [x] Update `docs/DEMO.md` to mention the manifest.
- [x] Verify package build, manifest content, packaged CLI `OK`, Harness verify, trace, and commit.

## US-042 Demo Release Manifest Review

- Demo package now includes `manifest.txt` with build timestamp, app/CLI artifacts, smoke commands, and expected integrity token.
- `scripts/demo-package.sh` passed and manifest content was checked.
- Packaged CLI backup/list smoke proved `| OK`.
- `dotnet test ReserveForce.sln` passed: 71 tests.

## US-041 Demo Package Integrity Smoke Plan

- [x] Record Harness intake and story for demo package integrity smoke.
- [x] Update demo docs and packaged README with expected `OK` / `HASH_MISMATCH` integrity output.
- [x] Verify package build and packaged CLI `backups` output contains `OK`.
- [x] Run Harness story verify, trace, and commit.

## US-041 Demo Package Integrity Smoke Review

- Updated demo docs and packaged README with expected backup integrity tokens.
- `scripts/demo-package.sh` passed.
- Packaged CLI smoke proved `backups` output contains `| OK`.
- `dotnet test ReserveForce.sln` passed: 71 tests.

## US-040 CLI Backup Integrity Plan

- [x] Record Harness intake and story for CLI backup integrity.
- [x] Append integrity status to CLI `backups` output.
- [x] Add focused CLI tests for `OK` and `HASH_MISMATCH`.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, trace, and commit.

## US-040 CLI Backup Integrity Review

- CLI `backups` now shows the raw integrity token after the backup id.
- Focused CLI test covers `OK` and `HASH_MISMATCH`.
- `dotnet test ReserveForce.sln` passed: 71 tests.

## US-039 Restore Audit Status Plan

- [x] Record Harness intake and story for latest restore audit status.
- [x] Show latest restore audit summary in Avalonia refresh.
- [x] Print latest restore audit summary in CLI `status`.
- [x] Add focused UI and CLI tests.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, trace, and commit.

## US-039 Restore Audit Status Review

- UI now shows latest `RESTORE_COMPLETED` audit summary or a default no-restore message.
- CLI `status` prints latest restore summary when present.
- Fixed the initial SQLite `DateTimeOffset` ordering failure by materializing restore audit rows before ordering, matching existing local pattern.
- `dotnet test ReserveForce.sln` passed: 70 tests.

## US-038 Preserve Restore Evidence Plan

- [x] Record Harness intake and high-risk story for restore evidence preservation.
- [x] Add focused failing restore evidence test.
- [x] Preserve `BEFORE_RESTORE` backup metadata after restore.
- [x] Record restore-completed audit row after restore.
- [x] Verify with `dotnet test ReserveForce.sln`, Harness story verify, trace, and commit.

## US-038 Preserve Restore Evidence Review

- Fixed restore evidence loss by re-recording the `BEFORE_RESTORE` backup metadata after SQLite restore when absent.
- Added `RESTORE_COMPLETED` audit row after restore.
- Focused restore test failed before the fix and passed after it.
- `dotnet test ReserveForce.sln` passed: 69 tests.

## US-037 Backup Restore Demo Polish Plan

- [x] Commit US-036 manual backup/restore UI checkpoint.
- [x] Record Harness intake and story for backup/restore demo polish.
- [x] Add guarded CLI `backup` and `restore --confirm` smoke commands using existing services.
- [x] Update demo package README and `docs/DEMO.md`.
- [x] Add focused CLI tests.
- [x] Verify with `dotnet test ReserveForce.sln`, demo package smoke, Harness story verify, and trace.

## US-037 Backup Restore Demo Polish Review

- Added aggregate-only CLI `backup` and confirmed `restore` commands for demo smoke use.
- Updated demo package to include `ReserveForce.Cli.dll` because the packaged README references CLI smoke commands.
- `dotnet test ReserveForce.sln` passed: 69 tests.
- `scripts/demo-package.sh` passed and packaged CLI backup/list smoke passed against a temp database.

## US-036 Manual Backup Restore UI Plan

- [x] Record Harness intake and story for manual backup/restore UI.
- [x] Add Avalonia ViewModel manual backup action using `ManualBackupService`.
- [x] Show recent backup integrity using `BackupIntegrityVerifier`.
- [x] Add restore action gated by selected-backup preflight and explicit confirmation.
- [x] Add focused tests for backup creation, integrity display, restore gating, and confirmed restore.
- [x] Verify with `dotnet test ReserveForce.sln`, app smoke, Harness story verify, and trace.

## US-036 Manual Backup Restore UI Review

- Added manual backup, integrity display, selected-backup preflight, explicit restore confirmation, and guarded restore to the existing Avalonia MVP surface.
- Reused `ManualBackupService`, `BackupIntegrityVerifier`, `BackupRestorePreflight`, and `BackupRestoreService`; no new backup/restore domain code was added.
- `dotnet test ReserveForce.sln` passed: 66 tests.
- Avalonia launch smoke passed: app stayed running until the 8s timeout with no stderr.

- [x] Record Harness intake for official Excel template analysis.
- [x] Inspect `QNDB_đợt_2_final.xlsx` without modifying it.
- [x] Extract sheet structure, dimensions, merged headers, hidden sheets/columns, validations, formulas, and print/template features.
- [x] Compare discovered workbook structure against `SPEC_v0.3.md` and `DB_SCHEMA_v0.2.md`.
- [x] Summarize Phase 1 implementation implications and verification path.

## Review

- `QNDB_đợt_2_final.xlsx` matches the 11-sheet official template list from `SPEC_v0.3.md`.
- The workbook contains personnel-like data; future docs/tests/screenshots must use fake data.
- Sheets 1, 4, and 5 have 299 STT rows and 156 populated CCCD values, so empty CCCD support is mandatory.
- Hidden lookup sheets, hidden code columns, merged headers, validations, and print/filter settings are part of the contract.

## US-001 Implementation Plan

- [x] Record Harness intake for template detector implementation.
- [x] Create minimal .NET solution with `ReserveForce.Template` and `ReserveForce.Tests`.
- [x] Implement read-only official template detector.
- [x] Add tests for sheet order, hidden lookup sheets, header rows, and STT alignment.
- [x] Run `dotnet test`.
- [x] Update Harness story evidence and trace.

## US-001 Implementation Review

- Created `ReserveForce.sln`, `src/ReserveForce.Template`, and `tests/ReserveForce.Tests`.
- Added read-only `OfficialTemplateDetector` using ClosedXML.
- Added tests against the official workbook for sheet order, hidden lookup sheets, hidden columns, validation ranges, and STT/CCCD alignment.
- `dotnet test ReserveForce.sln` passed: 4 tests.
- Registered Harness `coverage` provider `dotnet-test`.

## US-001 Header Mapping Plan

- [x] Record Harness intake for header extraction.
- [x] Add read-only row 6/7 column header extraction.
- [x] Test required columns and merged child headers on sheets 1, 4, and 5.
- [x] Run `dotnet test`.
- [x] Update story evidence and trace.

## US-001 Header Mapping Review

- Added `ColumnHeader` extraction for rows 6 and 7.
- Kept mapping literal: no canonical field guessing yet.
- `dotnet test ReserveForce.sln` passed: 6 tests.

## US-001 Column Metadata Plan

- [x] Record Harness intake for required/hidden/validation metadata.
- [x] Mark required columns from header `*`.
- [x] Mark hidden helper columns on headers.
- [x] Attach row-8 list validation formula where present.
- [x] Run `dotnet test`.
- [x] Update story evidence and trace.

## US-001 Column Metadata Review

- Added `IsRequired`, `IsHidden`, and `ValidationFormula` to column headers.
- Validation formula is read from the first data row cell for each column.
- `dotnet test ReserveForce.sln` passed: 8 tests.

## US-001 Lookup Resolution Plan

- [x] Record Harness intake for validation lookup resolution.
- [x] Resolve hidden-sheet validation range formulas into lookup values.
- [x] Test rank and administrative-unit validation lists.
- [x] Run `dotnet test`.
- [x] Update story evidence and trace.

## US-001 Lookup Resolution Review

- Added `ValidationLookup` collection keyed by validation formula.
- Resolved direct hidden-sheet range formulas such as `DuLieuThamChieu!$CP$3:$CP$4`.
- `dotnet test ReserveForce.sln` passed: 9 tests.

## US-001 Lookup Name-Code Plan

- [x] Record Harness intake for lookup name-code pairs.
- [x] Read adjacent code values for validation lookup names.
- [x] Test reserve-grade and administrative-unit name/code pairs.
- [x] Run `dotnet test`.
- [x] Update story evidence and trace.

## US-001 Lookup Name-Code Review

- Added `LookupItem(Name, Code)` for validation lookup entries.
- Codes are read from the adjacent column next to the validation name range.
- `dotnet test ReserveForce.sln` passed: 10 tests.

## US-001 Safe Template Copy Plan

- [x] Record Harness intake for safe template copy.
- [x] Add copy method that refuses to overwrite by default.
- [x] Test copied workbook is still detected as official template.
- [x] Test source workbook hash does not change.
- [x] Run `dotnet test`.
- [x] Update story evidence and trace.

## US-001 Safe Template Copy Review

- Added `OfficialTemplateWorkbook.CopyTemplate`.
- Copy refuses overwrite by default.
- Tests verify copied workbook is still official and source hash is unchanged.
- `dotnet test ReserveForce.sln` passed: 12 tests.

## US-001 LibreOffice Openability Review

- LibreOffice 24.2.7.2 converted a copied official template in headless mode.
- The converted workbook preserved expected sheet order, hidden lookup sheets, and merged headers in smoke checks.

## US-001 Harness Verification Review

- Added story verify command: `dotnet test ReserveForce.sln`.
- `scripts/bin/harness-cli story verify US-001` passed.
- US-001 is implemented for the foundation scope; full app E2E remains future work.

## US-002 SQLite Schema Rule Plan

- [x] Record Harness intake and story for SQLite schema rule proof.
- [x] Create `ReserveForce.Data` project.
- [x] Add EF Core SQLite 8.x.
- [x] Implement minimal `quan_nhan` entity and DbContext.
- [x] Add unique partial index for non-empty `citizen_id_normalized`.
- [x] Test multiple null CCCD records, duplicate non-null CCCD rejection, PK is `id`, and CCCD normalization.
- [x] Run `dotnet test` and Harness story verification.

## US-002 SQLite Schema Rule Review

- Added `ReserveForce.Data`.
- Added minimal `QuanNhan` and `ReserveForceDbContext`.
- Proved `id` is PK and `citizen_id_normalized` is unique only when present.
- Skipped SQLCipher, migrations, and full schema by scope.
- `dotnet test ReserveForce.sln` passed: 17 tests.
- `scripts/bin/harness-cli story verify US-002` passed.

## US-003 Minimal Import Staging Plan

- [x] Record Harness intake and story for minimal import staging.
- [x] Add minimal `import_batch` and `import_row` entities.
- [x] Create `ReserveForce.Import` staging service.
- [x] Stage sheets 1, 4, and 5 from the official workbook.
- [x] Test one batch, 299 sheet-1 rows, null CCCD preservation, and no `quan_nhan` writes.
- [x] Run `dotnet test` and Harness story verification.

## US-003 Minimal Import Staging Review

- Added minimal staging tables to `ReserveForce.Data`.
- Added `ReserveForce.Import` with `OfficialTemplateStager`.
- Staging reads only STT and CCCD from sheets 1, 4, and 5.
- `raw_json` intentionally stores only row number, STT, and raw CCCD for now.
- `dotnet test ReserveForce.sln` passed: 21 tests.
- `scripts/bin/harness-cli story verify US-003` passed.

## US-004 Minimal Staged CCCD Quality Scan Plan

- [x] Record Harness intake and story for staged CCCD quality scan.
- [x] Add minimal `data_quality_issue` entity.
- [x] Add scanner for `MISSING_CCCD` and `INVALID_CCCD`.
- [x] Make scanner clear existing batch issues before re-scan.
- [x] Test missing, invalid, valid, and idempotent scan behavior.
- [x] Run `dotnet test` and Harness story verification.

## US-004 Minimal Staged CCCD Quality Scan Review

- Added minimal `DataQualityIssue`.
- Added `StagedCccdQualityScanner`.
- Scanner handles `MISSING_CCCD`, `INVALID_CCCD`, valid CCCD, and re-scan clearing.
- `dotnet test ReserveForce.sln` passed: 25 tests.
- `scripts/bin/harness-cli story verify US-004` passed.

## US-005 Minimal Import Commit Plan

- [x] Record Harness intake and story for minimal import commit.
- [x] Extend staging `raw_json` with `full_name_raw` from sheet 1 column F.
- [x] Add create-only import committer for sheet 1.
- [x] Skip rows with `ERROR` issues.
- [x] Allow missing-CCCD warning rows.
- [x] Test internal ID creation and minimal field mapping.
- [x] Run `dotnet test` and Harness story verification.

## US-005 Minimal Import Commit Review

- Added `MinimalImportCommitter`.
- Commit uses only sheet `1.Thông tin chung`.
- Rows with `ERROR` issues are skipped; missing-CCCD warning rows can create personnel.
- Mapping remains minimal: `full_name`, `full_name_normalized`, `citizen_id_normalized`, timestamps.
- Skipped existing-record update and conflict review by scope.
- `dotnet test ReserveForce.sln` passed: 30 tests.
- `scripts/bin/harness-cli story verify US-005` passed.

## US-006 Minimal CCCD Conflict Detection Plan

- [x] Record Harness intake and story for CCCD conflict detection.
- [x] Add minimal `import_conflict` entity.
- [x] Add scanner for `CITIZEN_ID_EXISTS`.
- [x] Make committer skip rows with pending conflicts.
- [x] Test conflict creation, conflict skip, and non-conflict commit.
- [x] Run `dotnet test` and Harness story verification.

## US-006 Minimal CCCD Conflict Detection Review

- Added minimal `ImportConflict`.
- Added `StagedCccdConflictDetector`.
- `MinimalImportCommitter` skips rows with pending conflicts.
- Skipped conflict resolution, diff fields, UI, and AI explanation.
- `dotnet test ReserveForce.sln` passed: 33 tests.
- `scripts/bin/harness-cli story verify US-006` passed.

## US-007 Minimal CCCD Conflict Resolution Plan

- [x] Record Harness intake and story for minimal conflict resolution.
- [x] Add minimal conflict resolution fields and resolver.
- [x] Keep committer from writing rows resolved as keep-existing or skip-row.
- [x] Test keep-existing and skip-row behavior.
- [x] Run `dotnet test` and Harness story verification.

## US-007 Minimal CCCD Conflict Resolution Review

- Added minimal `resolved_action` and `resolved_at` fields to `ImportConflict`.
- Added `MinimalConflictResolver` for `KEEP_EXISTING` and `SKIP_IMPORT_ROW`.
- `MinimalImportCommitter` skips pending conflicts and resolved no-write conflict actions.
- Skipped `UPDATE_FROM_IMPORT`, field merge, UI, audit, and AI explanation by scope.
- `dotnet test ReserveForce.sln` passed: 36 tests.
- `scripts/bin/harness-cli story verify US-007` passed.

## US-008 Minimal In-File CCCD Duplicate Scan Plan

- [x] Record Harness intake and story for staged duplicate CCCD scan.
- [x] Extend existing staged CCCD quality scanner with sheet-1 duplicate detection.
- [x] Test duplicate valid CCCD creates `ERROR / DUPLICATE_CCCD`.
- [x] Test duplicate rows are skipped by minimal commit.
- [x] Run `dotnet test` and Harness story verification.

## US-008 Minimal In-File CCCD Duplicate Scan Review

- Extended `StagedCccdQualityScanner` to create `ERROR / DUPLICATE_CCCD` for duplicate valid CCCD values in sheet `1.Thông tin chung`.
- Duplicate rows are skipped by existing `MinimalImportCommitter` error handling.
- Cross-sheet repeated CCCD values are allowed in this slice because sheets 1/4/5 can refer to the same person.
- Skipped `DUPLICATE_IN_FILE` conflict review, UI, and cross-sheet person linking by scope.
- `dotnet test ReserveForce.sln` passed: 39 tests.
- `scripts/bin/harness-cli story verify US-008` passed.

## US-009 Minimal Missing Full Name Scan Plan

- [x] Record Harness intake and story for missing full-name scan.
- [x] Extend existing staged quality scanner with sheet-1 `full_name_raw` check.
- [x] Test missing or blank full name creates `ERROR / MISSING_FULL_NAME`.
- [x] Test rows missing full name are skipped by minimal commit.
- [x] Run `dotnet test` and Harness story verification.

## US-009 Minimal Missing Full Name Scan Review

- Extended `StagedCccdQualityScanner` to create `ERROR / MISSING_FULL_NAME` when sheet `1.Thông tin chung` lacks usable `full_name_raw`.
- Rows missing full name are skipped by existing `MinimalImportCommitter` error handling.
- Existing missing, invalid, and duplicate CCCD scan behavior remains covered.
- Skipped non-sheet-1 full-name checks, UI, and broader required-field scan by scope.
- `dotnet test ReserveForce.sln` passed: 42 tests.
- `scripts/bin/harness-cli story verify US-009` passed.

## US-010 Minimal Import Batch Summary Counts Plan

- [x] Record Harness intake and story for minimal batch summary counts.
- [x] Add minimal count fields to `ImportBatch`.
- [x] Add a refresher for total, warning, error, and conflict row counts.
- [x] Test counts refresh and idempotent update behavior.
- [x] Run `dotnet test` and Harness story verification.

## US-010 Minimal Import Batch Summary Counts Review

- Added minimal count fields to `ImportBatch`: `TotalRows`, `WarningRows`, `ErrorRows`, and `ConflictRows`.
- Added `ImportBatchSummaryRefresher` to refresh counts from staged rows, distinct issue rows, and pending conflicts.
- Re-running the refresher overwrites stale counts.
- Skipped `success_rows` and `skipped_rows` because rows do not yet have durable commit outcome state.
- `dotnet test ReserveForce.sln` passed: 44 tests.
- `scripts/bin/harness-cli story verify US-010` passed.

## US-011 Minimal Import Row Commit Outcome Plan

- [x] Record Harness intake and story for minimal import row commit outcomes.
- [x] Add minimal row `commit_outcome` state and batch success/skipped counts.
- [x] Mark sheet-1 rows as created, skipped by error, or skipped by conflict during commit.
- [x] Test row outcomes, idempotent recommit prevention, and summary success/skipped counts.
- [x] Run `dotnet test` and Harness story verification.

## US-011 Minimal Import Row Commit Outcome Review

- Added `ImportRow.CommitOutcome` with minimal outcomes: `CREATED`, `SKIPPED_ERROR`, and `SKIPPED_CONFLICT`.
- `MinimalImportCommitter` now marks processed sheet-1 rows and ignores rows with an existing outcome on repeat runs.
- Added `ImportBatch.SuccessRows` and `ImportBatch.SkippedRows`; summary refresh now counts them from row outcomes.
- Kept outcome state separate from schema `action`, which represents planned import action rather than commit result.
- `dotnet test ReserveForce.sln` passed: 45 tests.
- `scripts/bin/harness-cli story verify US-011` passed.

## US-012 Minimal Imported Batch Status Plan

- [x] Record Harness intake and story for minimal imported batch status.
- [x] Mark batch `IMPORTED` after sheet-1 rows have commit outcomes.
- [x] Test successful, skipped-error, and skipped-conflict batch status.
- [x] Keep non-sheet-1 rows out of this minimal status decision.
- [x] Run `dotnet test` and Harness story verification.

## US-012 Minimal Imported Batch Status Review

- `MinimalImportCommitter` now marks an import batch `IMPORTED` after all sheet `1.Thông tin chung` rows have commit outcomes.
- Created rows, skipped-error rows, and skipped-conflict rows all complete the minimal commit processing.
- Non-sheet-1 rows do not block `IMPORTED` status in this slice.
- Skipped validation states, backup, audit log, cancellation, and UI workflow by scope.
- `dotnet test ReserveForce.sln` passed: 45 tests.
- `scripts/bin/harness-cli story verify US-012` passed.

## US-013 Minimal Official Template Import Pipeline Plan

- [x] Record Harness intake and story for a minimal import pipeline helper.
- [x] Add a thin pipeline that runs staging, quality scan, conflict detection, commit, and summary refresh.
- [x] Test the pipeline on the official workbook using a temp SQLite database.
- [x] Verify batch status, staged row counts, commit outcomes, summary counts, and personnel writes.
- [x] Run `dotnet test` and Harness story verification.

## US-013 Minimal Official Template Import Pipeline Review

- Added `OfficialTemplateImportPipeline` as a thin orchestration helper over existing import services.
- Pipeline order is staging, quality scan, conflict detection, minimal commit, then summary refresh.
- Added integration test against the official workbook in temp SQLite.
- Skipped UI workflow, backup, audit log, transaction wrapper, progress reporting, and new validation rules by scope.
- `dotnet test ReserveForce.sln` passed: 46 tests.
- `scripts/bin/harness-cli story verify US-013` passed.

## US-014 Minimal Backup Before Import Hook Plan

- [x] Record high-risk Harness intake and story for backup-before-import.
- [x] Add SQLite-native `.rfbackup` creation before minimal commit.
- [x] Wire backup into the official template import pipeline.
- [x] Test backup file exists and contains no committed personnel rows.
- [x] Run `dotnet test` and Harness story verification.

## US-014 Minimal Backup Before Import Hook Review

- Added `SqliteBackupCreator` using `SqliteConnection.BackupDatabase`.
- `OfficialTemplateImportPipeline` creates a `.rfbackup` after staging/scanning/conflict detection and before minimal commit.
- Integration test opens the backup database and proves `quan_nhan` has no committed rows while staged rows exist.
- Skipped encryption, restore, backup history, audit log, UI, and transaction wrapper by scope.
- `dotnet test ReserveForce.sln` passed: 46 tests.
- `scripts/bin/harness-cli story verify US-014` passed.

## US-015 Minimal Import Committed Audit Log Plan

- [x] Record high-risk Harness intake and story for import committed audit log.
- [x] Add minimal `audit_log` entity and mapping.
- [x] Add append-only audit service for `IMPORT_COMMITTED`.
- [x] Wire audit entry after minimal pipeline summary refresh.
- [x] Test audit entry action, entity, and summary.
- [x] Run `dotnet test` and Harness story verification.

## US-015 Minimal Import Committed Audit Log Review

- Added minimal `AuditLog` entity and DbContext mapping for `audit_log`.
- Added `ImportAuditLogger` to append one `IMPORT_COMMITTED` audit row for the import batch.
- `OfficialTemplateImportPipeline` logs audit after commit and summary refresh.
- Integration test asserts action, entity type, entity id, and summary.
- Skipped actor identity, hash-chain, audit UI, per-row audit, and backup audit by scope.
- `dotnet test ReserveForce.sln` passed: 46 tests.
- `scripts/bin/harness-cli story verify US-015` passed.

## US-016 Minimal Import Backup History Row Plan

- [x] Record high-risk Harness intake and story for backup metadata.
- [x] Add minimal backup history entity and SQLite mapping.
- [x] Record one backup metadata row after pre-commit backup creation.
- [x] Test pipeline creates both backup file and matching metadata row.
- [x] Run `dotnet test` and Harness story verification.

## US-016 Minimal Import Backup History Row Review

- Added minimal `ImportBackup` entity and DbContext mapping for `import_backup`.
- `OfficialTemplateImportPipeline` records the generated `.rfbackup` path for the import batch before personnel commit.
- Integration test asserts one backup metadata row points to the generated backup file.
- Skipped restore workflow, encryption, retention policy, and backup audit event by scope.
- `dotnet test ReserveForce.sln` passed: 46 tests.
- `scripts/bin/harness-cli story verify US-016` passed.

## US-017 Minimal Import Transaction Boundary Plan

- [x] Record high-risk Harness intake and story for import commit atomicity.
- [x] Wrap minimal import commit writes in one SQLite transaction.
- [x] Test a commit failure rolls back personnel rows, row outcomes, and batch status.
- [x] Run `dotnet test` and Harness story verification.

## US-017 Minimal Import Transaction Boundary Review

- `MinimalImportCommitter` wraps commit mutations and `SaveChangesAsync` in one database transaction.
- Added rollback proof using duplicate CCCD rows that trigger the SQLite unique index.
- The rollback test asserts no personnel rows, no row outcomes, and batch status remains `PENDING`.
- Skipped full pipeline transaction, retry system, and failure UI by scope.
- `dotnet test ReserveForce.sln` passed: 47 tests.

## US-018 Minimal Backup File Hash Metadata Plan

- [x] Record high-risk Harness intake and story for backup hash metadata.
- [x] Add minimal backup hash field and SQLite mapping.
- [x] Store SHA-256 for the generated pre-import `.rfbackup`.
- [x] Test backup metadata hash matches the generated file.
- [x] Run `dotnet test` and Harness story verification.

## US-018 Minimal Backup File Hash Metadata Review

- Added `backup_file_hash` to minimal `ImportBackup` metadata.
- `OfficialTemplateImportPipeline` stores SHA-256 for the generated `.rfbackup`.
- Integration test asserts the stored hash matches the backup file.
- Skipped restore-time integrity checks, hash-chain audit, and backup encryption by scope.
- `dotnet test ReserveForce.sln` passed: 47 tests.

## US-019 Minimal Backup Name And Type Metadata Plan

- [x] Record high-risk Harness intake and story for backup name/type metadata.
- [x] Add backup file name and backup type fields to minimal metadata.
- [x] Store generated file name and `BEFORE_IMPORT` type.
- [x] Test metadata name/type matches the generated pre-import backup.
- [x] Run `dotnet test` and Harness story verification.

## US-019 Minimal Backup Name And Type Metadata Review

- Added backup file name and backup type fields to minimal `ImportBackup` metadata.
- `OfficialTemplateImportPipeline` stores the generated file name and `BEFORE_IMPORT` type.
- Integration test asserts metadata name/type match the generated pre-import backup.
- Skipped manual backups, restore backups, and backup history UI by scope.
- `dotnet test ReserveForce.sln` passed: 47 tests.

## US-020 Minimal Backup Created Audit Log Plan

- [x] Record high-risk Harness intake and story for backup-created audit.
- [x] Append one `BACKUP_CREATED` audit row after pre-import backup metadata is saved.
- [x] Test backup-created audit precedes import-committed audit.
- [x] Run `dotnet test` and Harness story verification.

## US-020 Minimal Backup Created Audit Log Review

- Added `ImportAuditLogger.LogBackupCreatedAsync` for one `BACKUP_CREATED` audit row.
- `OfficialTemplateImportPipeline` logs backup creation after metadata is saved and before import commit.
- Integration test asserts `BACKUP_CREATED` then `IMPORT_COMMITTED`.
- Kept audit actor identity, hash-chain, and per-row audit out of scope.
- SQLite cannot order `DateTimeOffset` server-side, so the test orders audit rows in memory.
- `dotnet test ReserveForce.sln` passed: 47 tests.

## US-021 Minimal Backup Hash Verification Plan

- [x] Record high-risk Harness intake and story for backup hash verification.
- [x] Add minimal verifier for stored backup SHA-256 versus file hash.
- [x] Test intact backup passes and modified/missing backup fails.
- [x] Run `dotnet test` and Harness story verification.

## US-021 Minimal Backup Hash Verification Review

- Added `BackupIntegrityVerifier` to compare stored backup SHA-256 with the file hash.
- Verifier returns false for missing or modified backup files.
- Tests cover matching, modified, and missing backup files.
- Skipped restore workflow, hash-chain audit, and backup encryption by scope.
- `dotnet test ReserveForce.sln` passed: 50 tests.

## US-022 Minimal Backup Integrity Reason Plan

- [x] Record high-risk Harness intake and story for backup integrity reason.
- [x] Add minimal integrity result with `OK`, `MISSING_FILE`, and `HASH_MISMATCH`.
- [x] Keep existing boolean verify method.
- [x] Test each integrity status.
- [x] Run `dotnet test` and Harness story verification.

## US-022 Minimal Backup Integrity Reason Review

- Added `BackupIntegrityResult` with `IsValid` and `Status`.
- `BackupIntegrityVerifier.CheckAsync` reports `OK`, `MISSING_FILE`, or `HASH_MISMATCH`.
- `VerifyAsync` remains as the pass/fail wrapper.
- Tests cover each status.
- Skipped restore workflow, user-facing error messages, and recovery actions by scope.
- `dotnet test ReserveForce.sln` passed: 50 tests.

## US-023 Minimal Manual SQLite Backup Plan

- [x] Record high-risk Harness intake and story for manual SQLite backup.
- [x] Allow backup metadata without an import batch.
- [x] Create manual SQLite backup with metadata, hash, and audit.
- [x] Test manual backup file, metadata, audit, and integrity verification.
- [x] Run `dotnet test` and Harness story verification.

## US-023 Minimal Manual SQLite Backup Review

- `ImportBackup.ImportBatchId` is nullable so non-import backups can be tracked.
- Added `SqliteBackupCreator.CreateManualBackupAsync` using the existing SQLite-native backup flow.
- Added `ManualBackupService` to create manual backup metadata, hash, and `BACKUP_CREATED` audit.
- Test asserts manual backup file, metadata, audit row, and hash verification.
- Skipped backup UI, restore workflow, and backup encryption by scope.
- `dotnet test ReserveForce.sln` passed: 51 tests.

## US-024 Minimal Backup History Query Plan

- [x] Record Harness intake and story for backup history query.
- [x] Add minimal query service for backup metadata.
- [x] List backups newest first without opening backup files.
- [x] Test ordering and missing-file tolerance.
- [x] Run `dotnet test` and Harness story verification.

## US-024 Minimal Backup History Query Review

- Added `BackupHistoryQuery.ListNewestFirstAsync`.
- Query returns backup metadata newest first and does not open backup files.
- Ordering is in memory because SQLite/EF cannot order `DateTimeOffset` server-side.
- Test covers newest-first order with missing backup files.
- Skipped backup history UI, pagination, and restore workflow by scope.
- `dotnet test ReserveForce.sln` passed: 52 tests.

## US-025 Minimal Backup History Type Filter Plan

- [x] Record Harness intake and story for backup history type filtering.
- [x] Add optional backup type filter to backup history query.
- [x] Test newest-first listing for a selected backup type.
- [x] Run `dotnet test` and Harness story verification.

## US-025 Minimal Backup History Type Filter Review

- `BackupHistoryQuery.ListNewestFirstAsync` now accepts an optional `backupType`.
- Query still returns metadata newest first and does not open backup files.
- Test covers filtering `MANUAL` backups away from `BEFORE_IMPORT`.
- Skipped backup history UI, pagination, and backup type validation beyond stored values by scope.
- `dotnet test ReserveForce.sln` passed: 53 tests.

## US-026 Minimal Backup History Limit Plan

- [x] Record Harness intake and story for backup history limit.
- [x] Add optional limit to backup history query.
- [x] Preserve backup type filtering with limit.
- [x] Test newest-N behavior.
- [x] Run `dotnet test` and Harness story verification.

## US-026 Minimal Backup History Limit Review

- `BackupHistoryQuery.ListNewestFirstAsync` now accepts optional `limit`.
- Limit is applied after backup type filtering and newest-first ordering.
- Non-positive limits return an empty list.
- Test covers newest manual backup when filtering and limiting together.
- Skipped pagination cursors, backup history UI, and server-side `DateTimeOffset` ordering by scope.
- `dotnet test ReserveForce.sln` passed: 54 tests.

## US-027 Minimal Restore Preflight Plan

- [x] Record high-risk Harness intake and story for restore preflight.
- [x] Add minimal preflight for backup hash and SQLite openability.
- [x] Test valid backup, hash mismatch, and invalid SQLite statuses.
- [x] Run `dotnet test` and Harness story verification.

## US-027 Minimal Restore Preflight Review

- Added `BackupRestorePreflight` that checks stored backup hash before SQLite openability.
- Preflight returns `OK`, `HASH_MISMATCH`, or `INVALID_SQLITE` for the covered cases.
- Tests cover valid manual backup, hash mismatch short-circuit, and invalid SQLite file with matching hash.
- Skipped restore mutation, restore confirmation UI, and restore audit log by scope.
- `dotnet test ReserveForce.sln` passed: 57 tests.

## US-028 Minimal Before Restore Backup Plan

- [x] Record high-risk Harness intake and story for before-restore backup.
- [x] Add SQLite-native before-restore backup creation.
- [x] Store `BEFORE_RESTORE` metadata, hash, and audit.
- [x] Test file prefix, metadata type, audit row, and integrity verification.
- [x] Run `dotnet test` and Harness story verification.

## US-028 Minimal Before Restore Backup Review

- Added SQLite-native `CreateBeforeRestoreBackupAsync`.
- `ManualBackupService.CreateBeforeRestoreAsync` records `BEFORE_RESTORE` metadata, hash, and `BACKUP_CREATED` audit.
- Test asserts before-restore file prefix, metadata type, audit row, and hash verification.
- Skipped restore mutation, restore confirmation UI, and restore audit log by scope.
- `dotnet test ReserveForce.sln` passed: 58 tests.

## US-029 Minimal SQLite Restore Mutation Plan

- [x] Record high-risk Harness intake and story for minimal SQLite restore.
- [x] Run restore preflight before mutation.
- [x] Create before-restore backup before restoring.
- [x] Restore verified backup into current file-backed SQLite database.
- [x] Test current data is replaced by backup data.
- [x] Run `dotnet test` and Harness story verification.

## US-029 Minimal SQLite Restore Mutation Review

- Added `BackupRestoreService.RestoreAsync` to run restore preflight before any mutation.
- Restore creates a `BEFORE_RESTORE` backup before replacing the current SQLite database.
- SQLite restore uses `SqliteConnection.BackupDatabase` and clears EF tracked entities after mutation.
- Test asserts current personnel data is replaced by the verified backup data and before-restore file exists.
- Skipped restore confirmation UI, restore audit log, and preserving backup metadata across full database replacement by scope.
- `dotnet test ReserveForce.sln` passed: 59 tests.

## US-030 Minimal Customer Showcase MVP Plan

- [x] Record Harness intake and story for a customer-showcase MVP surface.
- [x] Add a minimal console app over the existing import, backup, and audit services.
- [x] Add import, status, and backup-list commands with Vietnamese summary output.
- [x] Keep output aggregate-only because the official workbook contains personnel-like data.
- [x] Run `dotnet test`, smoke the console commands, and verify the Harness story.
- [x] Document result and skipped scope.

## US-030 Minimal Customer Showcase MVP Review

- Added `ReserveForce.Cli` with `import`, `status`, and `backups` commands.
- `import` creates/opens a file-backed SQLite database, runs the existing official-template import pipeline, creates a before-import backup, records audit rows, and prints aggregate Vietnamese summary counts.
- `status` prints current persisted counts without exposing row-level personnel data.
- `backups` lists backup metadata newest first.
- Added a regression test for CLI `status` over SQLite `DateTimeOffset` data.
- Skipped desktop UI, login, encryption, restore command exposure, and export because the shortest customer-showcase slice is the already-tested import/backup workflow.
- `dotnet test ReserveForce.sln --no-build` passed: 60 tests.
- Smoke commands passed for import, status, and backups against the official workbook.

## US-031 Minimal Avalonia Showcase UI Plan

- [x] Record Harness intake and story for a minimal Avalonia showcase UI.
- [x] Scaffold the smallest Avalonia desktop app that fits the existing .NET solution.
- [x] Reuse existing import, backup, audit, and status query behavior; do not duplicate backend rules in UI.
- [x] Build one Vietnamese dashboard for workbook path, database path, import action, status cards, and backup history.
- [x] Add one focused test for the UI status refresh path.
- [x] Run `dotnet test`, start the app for a smoke check, update Harness evidence and trace.

## US-031 Minimal Avalonia Showcase UI Review

- Added `ReserveForce.App` as a one-window Avalonia desktop app.
- The dashboard has Vietnamese labels, workbook/database path fields, picker buttons, async import, refresh, aggregate status cards, latest import summary, and backup history.
- The app reuses `OfficialTemplateImportPipeline` and `BackupHistoryQuery`; no import validation logic is duplicated in UI.
- The app auto-refreshes status at startup so an existing `data/qndb-showcase.db` is immediately visible.
- The UI shows aggregate counts only and does not expose row-level personnel data from the official workbook.
- Added `MainWindowViewModelTests.RefreshReadsAggregateStatusWithoutPersonnelDetails`.
- `dotnet build ReserveForce.sln` passed.
- `dotnet test ReserveForce.sln --no-build` passed: 61 tests.
- Desktop smoke passed with `timeout 8s dotnet run --no-build --project src/ReserveForce.App`.
- Visual check passed on Linux desktop: the main window rendered correctly with Vietnamese labels, status cards, latest import summary, and backup history.
- Skipped CRUD, export, restore button, login, encryption, and packaging because the customer showcase needs the shortest clickable import/backup MVP first.

## US-032 Demo Package Plan

- [x] Record Harness intake and story for demo packaging.
- [x] Add a minimal publish script for the Avalonia app.
- [x] Add demo walkthrough documentation.
- [x] Ignore generated local demo data.
- [x] Run package smoke and verification.

## US-032 Demo Package Review

- Added `scripts/demo-package.sh` to publish `ReserveForce.App` into `dist/qndb-showcase`.
- Added `docs/DEMO.md` and package-local `README-demo.txt` generation.
- Added `data/` to `.gitignore` because local DBs/backups can contain imported sensitive data.
- `scripts/demo-package.sh` passed.

## US-033 Import Result Detail Plan

- [x] Record Harness intake and story for import result detail.
- [x] Add aggregate issue summary to the UI.
- [x] Use Vietnamese labels for known quality issue codes.
- [x] Keep row-level personnel data out of the UI.
- [x] Add a focused view-model test.
- [x] Run verification.

## US-033 Import Result Detail Review

- Added latest-batch aggregate issue summary to the Avalonia dashboard.
- Known issue codes render as Vietnamese labels: missing CCCD, invalid CCCD, duplicate CCCD, missing full name.
- The summary stays aggregate-only and does not display personnel row values.
- Added view-model tests for no-issue and grouped-issue summaries.

## US-034 Minimal Official Template Export Plan

- [x] Record Harness intake and story for official template export.
- [x] Add a minimal exporter that writes to a new template copy.
- [x] Fill sheet `1.Thông tin chung` with STT, CCCD, and full name from imported personnel.
- [x] Add UI export path and export action.
- [x] Test output template detection and source workbook hash preservation.
- [x] Run test, openability smoke, and verification.

## US-034 Minimal Official Template Export Review

- Added `OfficialTemplateExporter`.
- Export copies the official template to a new output path, clears sheet `1.Thông tin chung` row content, and fills minimal imported fields: STT, CCCD, and full name.
- Added UI export path, file picker, and export action.
- Added CLI `export` command for repeatable smoke verification.
- Added exporter test for official-template detection, hidden lookup sheet preservation, filled cells, and source workbook hash preservation.
- Smoke import/export passed against the official workbook.
- LibreOffice headless conversion of exported workbook passed.
- Skipped broad field export, all-sheet export, code columns, formulas, restore UI, and encrypted package because this is the minimum customer showcase export.
