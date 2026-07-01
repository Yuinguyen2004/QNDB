# US-025 Minimal Backup History Type Filter

## Status

implemented

## Lane

normal

## Product Contract

Backup history metadata can be listed newest first for a selected `backup_type`.

## Scope

- Add optional backup type filtering to the existing backup history query.
- Preserve newest-first ordering.

## Out Of Scope

- Backup history UI.
- Pagination.
- Backup type validation beyond stored values.

## Validation

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-025
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 53 tests.
- Backup history query test asserts filtering by `MANUAL` backup type.
