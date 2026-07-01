# Validation

## Proof Strategy

Create a backup metadata row, verify the matching file, then alter the file and verify the check fails.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-021
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 50 tests.
- Backup integrity tests assert matching backup passes and modified or missing backup files fail.
