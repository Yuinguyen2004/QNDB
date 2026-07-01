# US-024 Minimal Backup History Query

## Status

implemented

## Lane

normal

## Product Contract

Backup metadata can be listed newest first without requiring the backup files to be opened.

## Scope

- Return backup metadata newest first.
- Do not verify or open backup files during listing.

## Out Of Scope

- Backup history UI.
- Pagination.
- Restore workflow.

## Validation

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-024
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 52 tests.
- Backup history query test asserts newest-first metadata order without requiring backup files to exist.
