# Validation

## Proof Strategy

Run the official-template import pipeline and assert `BACKUP_CREATED` appears before `IMPORT_COMMITTED`.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-020
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 47 tests.
- The official-template pipeline integration test asserts `BACKUP_CREATED` appears before `IMPORT_COMMITTED`.
