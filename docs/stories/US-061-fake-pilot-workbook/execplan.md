# Exec Plan

## Goal

Create a deterministic fake pilot workbook from the official template.

## Scope

In scope:

- Copy official template to an output workbook.
- Clear business-sheet data rows so real personnel-like data is removed.
- Write deterministic fake rows on sheets 1, 4, and 5.
- Include rows that trigger missing CCCD, invalid CCCD, duplicate CCCD, missing full name, invalid lookup, and conflict/update smoke.
- Add CLI command and tests.

Out of scope:

- Full fake population of all 11 sheets.
- Random data generation.
- Packaging the workbook into Windows bundle.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Existing behavior.
- Weak proof.

Hard gates:

- Sensitive data handling.

## Work Phases

1. Inspect template and import expectations.
2. Add deterministic generator using the existing ClosedXML path.
3. Add CLI surface for package scripts.
4. Validate template detection, import review results, privacy, and openability.

## Stop Conditions

Pause if fake generation would require weakening template preservation or copying real personnel-like rows.
