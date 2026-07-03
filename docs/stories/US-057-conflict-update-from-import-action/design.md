# Design

## Domain Model

Reuse `ImportConflict.ResolvedAction = UPDATE_FROM_IMPORT`.

## Application Flow

The resolver marks the conflict resolved. During commit, rows resolved as update load the existing `QuanNhan`, update the supported fields from staged sheet 1, mark the import row `UPDATED`, and append `PERSON_UPDATED` audit.

## Interface Contract

CLI:

- `resolve-conflict --conflict-id <id> --action UPDATE_FROM_IMPORT`

## Data Model

No schema changes.

## UI / Platform Impact

CLI proves the action before Avalonia review UI is built.

## Observability

`PERSON_UPDATED` audit includes a compact JSON diff for changed fields.

## Alternatives Considered

1. Merge every mapped sheet 1 field now. Rejected because only full name currently has a durable personnel column.
