# Validation

## Proof Strategy

Run the official-template import pipeline and assert backup metadata name/type match the generated pre-import backup.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-019
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 47 tests.
- The official-template pipeline integration test asserts backup file name and `BEFORE_IMPORT` type metadata.
