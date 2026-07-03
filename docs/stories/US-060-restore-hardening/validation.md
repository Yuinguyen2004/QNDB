# Validation

## Proof Strategy

Prove invalid external files are rejected before mutation, valid external backups restore through the existing guarded service, and restore output does not expose CCCD/passphrase.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Preflight rejects missing schema marker. |
| Integration | External backup file is registered and restored after preflight. |
| E2E | CLI `restore --backup-file --confirm` smoke. |
| Platform | Not applicable this slice. |
| Performance | Not applicable. |
| Logs/Audit | Restore creates before-restore backup and `RESTORE_COMPLETED` audit. |

## Fixtures

- Temp SQLite databases with fake names only.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-060
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 107 tests.
- Focused restore tests passed: 11 tests covering preflight, service restore, CLI restore, encrypted external restore, and wrong-passphrase rejection.
- CLI smoke passed: `restore --backup-file <file> --confirm` restored the external file, created a before-restore backup ID, and `people --limit 1` showed only masked CCCD.
- Security scan pending: Harness has no present `security-scan` provider in this environment.
