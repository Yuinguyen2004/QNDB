# US-026 Minimal Backup History Limit

## Status

implemented

## Lane

normal

## Product Contract

Backup history metadata query can return only the newest N rows while preserving type filtering.

## Scope

- Add optional result limit to backup history query.
- Keep newest-first ordering.
- Keep existing backup type filter.

## Out Of Scope

- Pagination cursors.
- Backup history UI.
- Server-side `DateTimeOffset` ordering.

## Validation

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-026
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 54 tests.
- Backup history query test asserts limiting after `MANUAL` type filtering.
