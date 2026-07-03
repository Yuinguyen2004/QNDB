# Validation

## Proof Strategy

Prove that review-only import creates a reviewable batch without personnel writes, and that commit requires explicit confirmation before backing up and writing personnel.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Commit command rejects missing `--confirm`. |
| Integration | Review-only batch has rows/issues/counts and no personnel. |
| E2E | CLI review-only then confirmed commit smoke. |
| Platform | Not in this story. |
| Logs/Audit | Confirmed commit creates backup and import audit. |

## Fixtures

- Official workbook fixture.
- Temporary SQLite database and backup directory.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-056
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 92 tests.
- `scripts/bin/harness-cli story verify US-056` passed.
- CLI review/commit smoke passed against the official workbook: review-only read 897 rows with 585 warnings and 14 errors, stayed `PENDING`, and created no personnel or backup; confirmed commit created 285 personnel and one `BEFORE_IMPORT` backup.
- Pipeline test proves review-only staging does not set row commit outcomes.
- CLI test proves `commit` rejects missing `--confirm`.
- Codex Security scan is still pending because the setup workspace requires Start scan.
