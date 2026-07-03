# US-064 Template Field Coverage

## Goal

Preserve official sheet 1 template fields after import so committed personnel records do not collapse to only CCCD and full name.

## Risk

High-risk: touches database schema, import commit behavior, export behavior, and user-visible personnel detail.

## Acceptance

- Imported personnel keep the original sheet 1 row fields.
- Export writes stored sheet 1 fields back into the official template copy.
- UI shows selected personnel's non-empty visible template fields read-only.
- Existing name/CCCD search and basic CRUD remain working.
