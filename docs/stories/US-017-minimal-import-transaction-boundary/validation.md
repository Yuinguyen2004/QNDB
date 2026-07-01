# Validation

## Proof Strategy

Force `MinimalImportCommitter` to hit a SQLite unique-index failure and assert no partial commit state persists.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-017
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 47 tests.
- Rollback test asserts duplicate CCCD failure leaves no `quan_nhan` rows, row outcomes, or imported batch status.
