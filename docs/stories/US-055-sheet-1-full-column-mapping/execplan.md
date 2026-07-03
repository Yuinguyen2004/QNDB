# Exec Plan

## Goal

Preserve all sheet 1 data in staging so later CRUD/export work can use the full official template row.

## Scope

In scope:

- Add `sheet1_cells` to sheet 1 `raw_json`.
- Preserve existing top-level fields for compatibility.
- Include hidden/required/validation metadata from template inspection.
- Add required and lookup validation from staged metadata.
- Focused tests against the official workbook.

Out of scope:

- Modeling 94 columns as 94 database properties.
- User-facing edit screen.
- Writing changes back to workbook.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Existing behavior.
- Weak proof.

Hard gates:

- Data loss or migration.

## Work Phases

1. Extend stager raw JSON.
2. Extend quality scanner for required and lookup issues.
3. Add focused tests.
4. Run validation and update Harness.

## Stop Conditions

Pause for human confirmation if:

- Official template column count cannot be determined.
- Hidden columns would be skipped or collapsed.
