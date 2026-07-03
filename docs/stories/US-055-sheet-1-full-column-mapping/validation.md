# Validation

## Proof Strategy

Prove sheet 1 raw staging contains all official columns, including hidden columns, and scanner raises template-derived required/lookup issues.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Required and lookup issues are created from staged metadata. |
| Integration | Official workbook sheet 1 row stores all 94 columns in `sheet1_cells`. |
| E2E | Not in this story. |
| Platform | Not applicable. |
| Logs/Audit | No sensitive raw values are printed. |

## Fixtures

- Official workbook fixture.
- Synthetic staged rows with invalid required/lookup metadata.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-055
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 89 tests.
- `scripts/bin/harness-cli story verify US-055` passed.
- CLI import smoke passed against the official workbook: 897 rows read, 285 created, 14 skipped, 585 warnings, 14 errors.
- Official workbook staging test proves `sheet1_cells` contains every inspected sheet 1 column, including hidden and required metadata.
- Scanner tests prove template required and lookup issues are surfaced as warnings.
- Codex Security scan is still pending because the setup workspace requires Start scan.
