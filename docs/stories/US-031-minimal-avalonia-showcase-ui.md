# US-031 Minimal Avalonia Showcase UI

## Status

implemented

## Lane

normal

## Product Contract

The project has a runnable Vietnamese desktop UI that demonstrates the implemented official-template import, SQLite persistence, before-import backup, and backup history summary without requiring a console command.

## Relevant Product Docs

- `SPEC_v0.3.md`
- `docs/product/official-excel-template.md`
- `docs/stories/US-030-minimal-customer-showcase-mvp.md`

## Acceptance Criteria

- The desktop app opens a single Vietnamese dashboard window.
- The user can choose an official Excel workbook path and SQLite database path.
- The user can run the existing official-template import pipeline from the UI without freezing the window.
- The UI shows aggregate counts for personnel, batches, backups, audit rows, latest import, and backup history.
- The UI does not print or display row-level personnel data from the official workbook.
- Existing tests remain green and at least one focused UI view-model test covers the status refresh path.

## Design Notes

- Surface: Avalonia desktop app.
- Commands: import workbook, refresh status.
- Queries: aggregate counts and backup metadata only.
- Tables: reuse existing SQLite tables.
- Domain rules: no UI-side reimplementation of import validation.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-031 --unit 1 --integration 1 --e2e 1 --platform 1`.

| Layer | Expected proof |
| --- | --- |
| Unit | View-model status refresh test. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | Run desktop app smoke long enough to render the main window. |
| Platform | Avalonia app starts on the local Linux desktop session. |
| Release | Not required. |

## Harness Delta

No harness change expected.

## Evidence

- Added `src/ReserveForce.App`, an Avalonia desktop app with one Vietnamese dashboard window.
- Dashboard supports workbook path, SQLite database path, file/database picker buttons, async import, refresh, aggregate status cards, latest import summary, and recent backup history.
- UI reuses the existing official-template import pipeline and aggregate query behavior.
- UI intentionally does not show row-level personnel data from the official workbook.
- Added `MainWindowViewModelTests.RefreshReadsAggregateStatusWithoutPersonnelDetails`.
- `dotnet build ReserveForce.sln` passed.
- `dotnet test ReserveForce.sln --no-build` passed: 61 tests.
- Desktop smoke passed: `timeout 8s dotnet run --no-build --project src/ReserveForce.App` kept the app alive until timeout.
- Visual check passed with the main window rendering Vietnamese labels, status cards, latest import summary, and backup history.
