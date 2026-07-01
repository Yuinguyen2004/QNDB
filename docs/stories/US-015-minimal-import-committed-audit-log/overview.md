# US-015 Minimal Import Committed Audit Log

## Status

implemented

# Overview

## Current Behavior

The minimal official-template import pipeline commits rows and refreshes summary counts without recording a product audit log entry.

## Target Behavior

The pipeline appends one `IMPORT_COMMITTED` audit log entry for the import batch after commit and summary refresh complete.

## Affected Users

- Future desktop operator reviewing import history.

## Affected Product Docs

- `SPEC_v0.3.md`
- `DB_SCHEMA_v0.2.md`

## Non-Goals

- Audit hash-chain.
- User identity.
- Audit UI.
- Audit for every row.
- Backup audit entry.
