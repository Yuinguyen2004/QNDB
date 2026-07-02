# US-036 Manual Backup Restore UI

## Status

implemented

## Lane

normal

## Product Contract

The Avalonia MVP lets an operator create a manual SQLite backup, see backup integrity in the recent backup list, and restore only after the selected backup passes restore preflight and the operator explicitly confirms the destructive action.

## Relevant Product Docs

- `docs/product/official-excel-template.md`

## Acceptance Criteria

- UI creates a `MANUAL` backup using the existing backup service.
- Recent backup rows show integrity status without exposing personnel data.
- Restore preflight must pass before restore is enabled.
- Restore requires explicit operator confirmation in the UI.
- Restore creates a before-restore backup through the existing restore service.
- Focused tests cover manual backup UI, integrity display, preflight gating, and confirmed restore.

## Design Notes

- Commands: add `CreateManualBackup`, `SelectBackup`, and guarded `RestoreSelectedBackup` ViewModel commands.
- Queries: reuse `BackupHistoryQuery`, `BackupIntegrityVerifier`, and `BackupRestorePreflight`.
- UI surfaces: extend the existing backup panel; no new window or wizard.
- Domain rules: no one-click restore; failed preflight or missing confirmation keeps restore disabled.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-036 --unit 1 --integration 1 --e2e 1 --platform 1`.

| Layer | Expected proof |
| --- | --- |
| Unit | ViewModel tests for backup action, integrity display, restore gating, confirmed restore. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | App smoke for backup panel behavior. |
| Platform | `dotnet build ReserveForce.sln`; desktop launch smoke if practical. |
| Release | Not in scope. |

## Harness Delta

None planned.

## Evidence

- Added Avalonia manual backup command using `ManualBackupService`.
- Backup list now shows integrity status from `BackupIntegrityVerifier`.
- Restore is enabled only after selected-backup preflight passes and the operator checks explicit confirmation.
- Restore uses existing `BackupRestoreService`, which creates a `BEFORE_RESTORE` backup before mutation.
- Added focused ViewModel tests for manual backup, integrity display, restore gating, and confirmed restore.
- `dotnet test ReserveForce.sln` passed: 66 tests.
- Avalonia launch smoke passed: app stayed running until the 8s timeout with no stderr.
