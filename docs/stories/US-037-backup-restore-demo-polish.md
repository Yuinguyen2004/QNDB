# US-037 Backup Restore Demo Polish

## Status

implemented

## Lane

normal

## Product Contract

The demo has a repeatable aggregate-only backup/restore smoke path that exercises manual backup and guarded restore without showing workbook row-level personnel data.

## Relevant Product Docs

- `docs/DEMO.md`

## Acceptance Criteria

- CLI can create a manual backup using the existing backup service.
- CLI can restore only when `--confirm` is supplied and restore preflight passes.
- Demo package instructions mention manual backup, integrity/preflight, and confirmed restore.
- Smoke proof stays aggregate-only.

## Design Notes

- Commands: add `backup` and `restore --backup-id <id> --confirm` to the existing CLI.
- Domain rules: restore must require `--confirm`; no one-command destructive restore.
- Scripts/docs: update existing demo package README and `docs/DEMO.md`; no new app surface.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-037 --unit 1 --integration 1 --e2e 1 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | CLI tests for manual backup and restore confirmation gate. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | CLI smoke path or demo package script. |
| Platform | Existing desktop package build only if touched. |
| Release | Not in scope. |

## Harness Delta

None planned.

## Evidence

- Added CLI `backup` command using `ManualBackupService`.
- Added CLI `restore --backup-id <id> --confirm` using `BackupRestoreService`; missing `--confirm` exits without restore.
- Updated demo package script to publish both `ReserveForce.App` and `ReserveForce.Cli`.
- Updated package README and `docs/DEMO.md` with manual backup, integrity/preflight, and confirmed restore steps.
- Added CLI tests for manual backup, missing-confirm restore refusal, and confirmed restore.
- `dotnet test ReserveForce.sln` passed: 69 tests.
- `scripts/demo-package.sh` passed.
- Packaged CLI smoke `backup` and `backups` passed against a temp SQLite database.
