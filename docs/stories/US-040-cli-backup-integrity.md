# US-040 CLI Backup Integrity

## Status

implemented

## Lane

normal

## Product Contract

The CLI `backups` command lists recent backup metadata with integrity status so demo smoke output shows whether each backup is usable.

## Acceptance Criteria

- CLI `backups` prints `OK` for an intact backup.
- CLI `backups` prints a failure status such as `HASH_MISMATCH` for a damaged backup.
- Existing backup metadata fields remain visible.
- Focused CLI tests cover valid and invalid integrity output.

## Design Notes

- Query: reuse `BackupHistoryQuery`.
- Integrity: reuse `BackupIntegrityVerifier`.
- Output: append the raw integrity status token to the existing pipe-separated line.
- Non-goals: backup repair, filtering, UI changes, audit viewer.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-040 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | CLI test for `OK` and `HASH_MISMATCH`. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | Not required; no new workflow. |
| Platform | Not required. |
| Release | Not in scope. |

## Harness Delta

None planned.

## Evidence

- CLI `backups` now appends backup integrity status from `BackupIntegrityVerifier`.
- Added focused CLI test proving `OK` before file damage and `HASH_MISMATCH` after file damage.
- `dotnet test ReserveForce.sln` passed: 71 tests.
