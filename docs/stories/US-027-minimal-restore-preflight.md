# US-027 Minimal Restore Preflight

## Status

implemented

## Lane

high-risk

## Product Contract

Restore preflight verifies backup hash and that the backup file opens as SQLite, without mutating the current database.

## Scope

- Reuse backup integrity verification.
- Check SQLite openability.
- Return a minimal status.

## Out Of Scope

- Restore mutation.
- Restore confirmation UI.
- Restore audit log.

## Validation

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-027
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 57 tests.
- Restore preflight tests cover valid backup, hash mismatch, and invalid SQLite backup statuses.
