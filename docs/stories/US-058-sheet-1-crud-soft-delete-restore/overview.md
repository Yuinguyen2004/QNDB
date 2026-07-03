# Overview

## Current Behavior

Personnel records can be imported and listed, but there is no app service for creating, updating, soft deleting, or restoring records.

## Target Behavior

The pilot supports CRUD for core sheet 1 personnel fields with soft delete and restore. Deleted records are hidden from normal list/export paths and all mutations write audit records.

## Affected Users

- Local pilot operator editing imported personnel records.

## Affected Product Docs

- `docs/product/official-excel-template.md`

## Non-Goals

- Full Avalonia edit screen.
- Modeling every sheet 1 column as a database property.
- Permanent deletion.
