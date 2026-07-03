# Validation

## Proof Strategy

Prove encryption through behavior, not metadata: a database created with a passphrase opens with that passphrase and fails without it or with a wrong passphrase. Prove backups from the encrypted source also require the passphrase.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Connection string builder never logs or stores passphrase. |
| Integration | Encrypted database opens with correct passphrase and rejects missing/wrong passphrase. |
| E2E | Not in this story. |
| Platform | `dotnet test` exercises SQLCipher native assets on the current dev runtime. |
| Performance | Not required. |
| Logs/Audit | No passphrase output in test command or code paths. |

## Fixtures

- Temporary file-backed SQLite database.
- Test passphrase held only in memory.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-053
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 84 tests.
- `scripts/bin/harness-cli story verify US-053` passed.
- CLI status smoke passed against a temporary database.
- SQLCipher package assets resolved through `SQLitePCLRaw.bundle_e_sqlcipher`.
- Codex Security diff-scan setup workspace `65f7b98b-bb8c-4e9c-bd77-f4f80ae1a2d5` opened for the working-tree diff, but `await_codex_security_scan_start` timed out before the scan started.
