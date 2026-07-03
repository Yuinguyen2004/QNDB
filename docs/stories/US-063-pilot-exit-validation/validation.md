# Validation

## Proof Strategy

Use current-state command output, test results, package contents, and source inspection to decide whether each pilot requirement is complete, incomplete, or unverified.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Existing focused tests plus passphrase surface tests. |
| Integration | Encrypted DB smoke with review, conflict resolution, commit, CRUD, backup, export. |
| E2E | Package/fake workbook smoke and aggregate privacy checks. |
| Platform | Windows package content proof; no Windows VM execution in this environment. |
| Performance | Not applicable. |
| Logs/Audit | Audit rows for import, backup, restore, and CRUD checked through tests/smoke. |

## Fixtures

- `dist/qndb-pilot-win-x64/training/qndb-pilot-fake.xlsx`.
- Temp encrypted SQLite database.

## Commands

```text
dotnet test ReserveForce.sln
scripts/demo-package.sh
scripts/bin/harness-cli story verify US-063
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 113 tests.
- `dotnet test ReserveForce.sln --filter MainWindowViewModelTests` passed: 15 tests.
- `scripts/demo-package.sh` rebuilt `dist/qndb-pilot-win-x64`.
- Package manifest contains `Self-contained: true` and passphrase placeholder smoke commands.
- Package content check found no real `QNDB_*.xlsx` or `*final*.xlsx` workbook under `dist/qndb-pilot-win-x64`.
- `file dist/qndb-pilot-win-x64/ReserveForce.App.exe dist/qndb-pilot-win-x64/ReserveForce.Cli.exe` reports PE32+ x86-64 Windows executables.
- Encrypted CLI E2E smoke passed with `--passphrase`: review fake workbook, commit reviewed batch, masked people output, CRUD update/soft delete/restore, manual backup, backup integrity list with `OK`, and export file creation.
- E2E privacy grep found no entered passphrase and no raw known CCCD values in command output.
- Avalonia launch smoke `timeout 8s dotnet run --project src/ReserveForce.App` timed out as expected with no stderr.
- Packaged fake workbook has 11 worksheets and preserves hidden lookup sheets `DuLieuThamChieu` and `DataSelect`.
- LibreOffice headless openability smoke passed for `dist/qndb-pilot-win-x64/training/qndb-pilot-fake.xlsx`.
- `scripts/bin/harness-cli query tools --capability security-scan --status present` returned no providers, so security-scan is inactive in this environment and was skipped rather than claimed.

## Requirement Audit

| Requirement | Status | Evidence |
| --- | --- | --- |
| Single-user local Windows desktop pilot | Complete | Self-contained `win-x64` package with App/CLI PE32+ x64 executables. |
| User-set passphrase for encrypted DB/backups | Complete | CLI `--passphrase`, masked UI passphrase, UI commands disabled without passphrase, encrypted tests prove wrong/missing passphrase fails. |
| No login/roles | Complete | No auth or authorization surface added. |
| Round-trip 11-sheet template | Complete for pilot scope | Fake workbook package preserves 11 worksheets and hidden lookup sheets; export smoke creates workbook. Non-sheet-1 business sheets remain preservation-only unless requested. |
| Sheet 1 full mapping and validation | Complete | US-055/US-058 tests plus final full suite. |
| Import review/conflict before commit | Complete | Review-only and commit E2E smoke passed; US-056/US-057 covered conflict actions. |
| Full CRUD with soft delete/restore | Complete | CLI E2E ran update, soft delete, and restore; ViewModel tests cover UI CRUD path. |
| Audit and backup before risky writes | Complete | Prior story tests cover import, CRUD, restore, backup audit; final E2E confirms backup integrity. |
| External restore hardening | Complete | US-060 tests and story evidence cover encrypted preflight/schema checks. |
| Fake training workbook | Complete | Package includes fake workbook only; no official workbook packaged. |
| Validation/hardening after each part | Complete with environment caveat | Test, smoke, privacy, package, openability, and Harness verification evidence recorded; external security-scan provider is not equipped. |

## Residual Gaps

- No Windows VM execution was performed in this Linux environment; platform proof is package artifact inspection and self-contained `win-x64` publish output.
- Security scan was not run because Harness has no present `security-scan` provider registered in this environment.
