# Validation

## Proof Strategy

Run the official-template import pipeline and compare stored backup metadata hash with the generated `.rfbackup` file hash.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-018
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 47 tests.
- The official-template pipeline integration test asserts stored backup hash matches the generated `.rfbackup`.
