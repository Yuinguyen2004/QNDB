# Overview

## Current Behavior

CCCD conflicts can be resolved as `KEEP_EXISTING` or `SKIP_IMPORT_ROW`; both actions skip the incoming row during commit.

## Target Behavior

The review flow supports `UPDATE_FROM_IMPORT` for CCCD conflicts. The action updates the existing personnel record from the staged sheet 1 row, records changed fields, and writes audit evidence.

## Affected Users

- Local pilot operator resolving import conflicts.

## Affected Product Docs

- `docs/product/official-excel-template.md`

## Non-Goals

- Per-field merge UI.
- Updating all sheet 1 mapped fields into dedicated database columns.
- Multi-user approval workflow.
