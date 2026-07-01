# Validation

## Proof Strategy

Assert backup integrity verification reports distinct statuses for intact, missing, and modified backup files.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-022
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 50 tests.
- Backup integrity tests assert `OK`, `MISSING_FILE`, and `HASH_MISMATCH` statuses.
