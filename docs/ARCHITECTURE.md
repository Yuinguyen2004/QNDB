# Architecture

Current scope and proof status: [PROJECT_STATUS.md](PROJECT_STATUS.md).

## Components

```text
Avalonia App ─┐
              ├─> Import services ─> Template services ─> ClosedXML workbooks
CLI ──────────┘          └─> EF Core DbContext ─> SQLite.Core + SQLCipher
```

| Project | Responsibility | Depends on |
| --- | --- | --- |
| `ReserveForce.App` | Vietnamese Avalonia 12.0.5 desktop UI | `Data`, `Import` |
| `ReserveForce.Cli` | operator and package command surface | `Data`, `Import` |
| `ReserveForce.Import` | review/commit imports, quality/conflicts, backups, restore, export | `Data`, `Template`, ClosedXML |
| `ReserveForce.Template` | official workbook inspection/copy/metadata | ClosedXML |
| `ReserveForce.Data` | EF Core entity mapping and SQLCipher-backed SQLite access | EF Core SQLite.Core, SQLCipher |
| `ReserveForce.Tests` | unit, integration, UI-view-model, and workflow proof | all product projects |

## Data boundaries

- App and CLI collect paths/passphrases and invoke shared services; the app must
  not open a database before a passphrase is supplied.
- The app remembers only the last database path. It never persists the
  passphrase.
- Excel files enter through official-template or legacy intake. Both create a
  reviewable batch; commit is an explicit later action.
- `ReserveForce.Template` treats the official workbook structure as a contract.
  Export starts from a template copy, retaining its workbook structure.
- `ReserveForce.Data` owns seven mapped tables: `quan_nhan`, `import_batch`,
  `import_row`, `data_quality_issue`, `import_conflict`, `audit_log`, and
  `import_backup`. Schema migration version is 3.
- SQLCipher protects local database and backup workflows. Backup/restore has
  hash and schema preflight gates; destructive restore requires confirmation.

## Dependency rules

- UI and CLI do not implement workbook parsing, persistence rules, or direct
  SQL operations.
- Import services depend on data/template projects, never on Avalonia or CLI.
- Template services inspect and copy workbooks; they do not access the database.
- OCR tooling under `tools/ocr-paddle` is a separate Python lab, not a product
  dependency or import path.

## Deployment boundary

The current distributable is a self-contained Windows `win-x64` pilot built by
`scripts/demo-package.sh`. It contains the app, CLI, runtime, fake workbook,
operator README, and manifest; it must not contain the official workbook or OCR
lab artifacts. Linux is currently a development/validation environment, not a
released product package.
