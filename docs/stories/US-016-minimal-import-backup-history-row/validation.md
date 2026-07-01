# Validation

## Proof Strategy

Run the official-template import pipeline and prove the generated `.rfbackup` has one matching durable metadata row.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-016
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 46 tests.
- `scripts/bin/harness-cli story verify US-016` passed with `dotnet test ReserveForce.sln`.
- The pipeline integration test asserts one `import_backup` row for the import batch and generated `.rfbackup` path.
