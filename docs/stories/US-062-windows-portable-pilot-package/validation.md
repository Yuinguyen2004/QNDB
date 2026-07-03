# Validation

## Proof Strategy

Prove the package builds, includes the Windows app/CLI artifacts, includes the fake workbook, documents smoke commands in Vietnamese, and does not include real official workbook data.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Existing package-related tests remain green. |
| Integration | `scripts/demo-package.sh` creates package with README, manifest, and fake workbook. |
| E2E | Package manifest smoke commands are present and use fake workbook. |
| Platform | `win-x64` publish artifacts exist. |
| Performance | Not applicable. |
| Logs/Audit | Manifest records privacy expectations. |

## Fixtures

- `data/training/qndb-pilot-fake.xlsx`, generated from US-061.

## Commands

```text
scripts/demo-package.sh
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-062
```

## Acceptance Evidence

- `scripts/demo-package.sh` passed and created `dist/qndb-pilot-win-x64`.
- Package contains Windows PE x64 `ReserveForce.App.exe` and `ReserveForce.Cli.exe`.
- Manifest records `Runtime: win-x64` and `Self-contained: true`.
- Package contains `training/qndb-pilot-fake.xlsx`; no real `QNDB_*.xlsx` or `*final*.xlsx` workbook was found in the package.
- Packaged fake workbook has 11 sheets with hidden lookup sheets preserved.
- Packaged fake workbook review-only smoke passed using local CLI: 21 rows read, 9 warnings, 6 errors, aggregate-only output.
- README/manifest privacy check found no raw known CCCD or passphrase values.
- `dotnet test ReserveForce.sln` passed: 111 tests.
