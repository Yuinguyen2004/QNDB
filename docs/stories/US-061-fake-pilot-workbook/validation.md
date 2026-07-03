# Validation

## Proof Strategy

Prove the output workbook remains an official template, contains only deterministic fake sheet-1 names/CCCD values in staged rows, triggers the expected review issue classes, and opens after generation.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Generator refuses overwrite and preserves source hash. |
| Integration | Generated workbook imports through review and emits expected issue/conflict classes. |
| E2E | CLI `fake-workbook`, `import --review-only`, and privacy check. |
| Platform | LibreOffice openability smoke when available. |
| Performance | Not applicable. |
| Logs/Audit | Not applicable; no database mutation. |

## Fixtures

- Local official workbook `QNDB_đợt_2_final.xlsx`.
- Deterministic fake rows only.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-061
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 111 tests.
- Focused fake workbook tests passed: generator preserves source hash, refuses overwrite, output remains an official template, and review detects missing CCCD, invalid CCCD, duplicate CCCD, missing full name, missing required field, invalid lookup, and conflicts.
- CLI generated `data/training/qndb-pilot-fake.xlsx`.
- CLI review-only smoke passed: 21 rows read, 9 warnings, 6 errors, 3 conflicts, with no raw CCCD/passphrase-like output.
- LibreOffice headless conversion/openability smoke passed.
- Privacy check found 0 business data rows with values outside the deterministic fake rows.
