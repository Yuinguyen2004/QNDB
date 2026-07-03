# Overview

## Current Behavior

Sheet `1.Thông tin chung` staging stores only row number, STT, raw CCCD, and raw full name. The remaining official template columns are not preserved in import staging.

## Target Behavior

Sheet 1 staging stores every official column with header, hidden, required, validation, and cell value metadata while keeping existing top-level fields used by current commit and scan code.

## Affected Users

- Local pilot operator reviewing and correcting imported personnel.

## Affected Product Docs

- `docs/product/official-excel-template.md`

## Non-Goals

- Sheet 1 CRUD UI.
- Database columns for all sheet 1 fields.
- Editing or saving the source workbook.
