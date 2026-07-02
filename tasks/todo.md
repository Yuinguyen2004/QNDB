# Todo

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
