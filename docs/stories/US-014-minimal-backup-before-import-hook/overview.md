# US-014 Minimal Backup Before Import Hook

## Status

implemented

# Overview

## Current Behavior

The minimal official-template pipeline stages, scans, detects conflicts, commits, and refreshes summary counts without creating a backup.

## Target Behavior

The pipeline creates a SQLite `.rfbackup` file after staging/scanning/conflict detection and before minimal commit writes personnel rows.

## Affected Users

- Future desktop operator importing official QNDB workbooks.

## Affected Product Docs

- `SPEC_v0.3.md`
- `DB_SCHEMA_v0.2.md`

## Non-Goals

- Encrypted backup.
- Backup history table.
- Restore workflow.
- Audit log.
- UI.
