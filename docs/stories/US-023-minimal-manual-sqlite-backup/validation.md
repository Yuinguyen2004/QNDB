# Validation

## Proof Strategy

Create a manual backup from a temp SQLite database and assert file, metadata, hash verification, and audit row.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-023
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 51 tests.
- Manual backup test asserts generated file, metadata, audit row, and hash verification.
