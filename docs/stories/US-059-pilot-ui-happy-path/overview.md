# Overview

## Current Behavior

The Avalonia UI can import in one step, list/search personnel, create backup, restore selected backup, and export. Review-only import, confirmed commit, and personnel CRUD are available through CLI but not the UI.

## Target Behavior

The Avalonia UI exposes the pilot happy path: open/create local database, review import, commit reviewed batch, view/search/edit personnel, soft delete/restore, backup, and export.

## Affected Users

- Local pilot operator.

## Affected Product Docs

- `docs/product/official-excel-template.md`

## Non-Goals

- Full conflict grid.
- Passphrase prompt UI.
- Rich 93-column edit surface.
