# Lessons

## Tooling Memory

- Start future sessions by reading this file and `tasks/todo.md` before work.
- Use `scripts/bin/harness-cli` as the project operating tool for intake, stories, trace, matrix, backlog, decisions, and audit.
- Current local baseline is suitable for .NET work: `dotnet` SDK 8/10, `sqlite3`, `git`, `rg`, `libreoffice`, and `python3` are available.
- Use `rg` first for repository search.
- Use Codex Security tools when source code touches auth, audit, sensitive data, backup/restore, SQL/database boundaries, or import/export trust boundaries.
- Use spreadsheet/document tooling for official Excel template inspection, `.xlsx` render/round-trip checks, and export verification.
- Use official documentation lookup for Avalonia, EF Core, SQLCipher, ClosedXML/OpenXML, and .NET behavior when API details may have changed.
- Use browser/computer-use tools only when UI or desktop behavior needs visual verification.
- Use subagents only for clearly separable work, such as Excel template analysis, schema/story decomposition, or independent verification.
- Before spawning subagents, prefer the global custom executor that matches the work: `research_executor` for read-only evidence, `software_executor` for code/build/test execution, `spreadsheet_executor` for workbooks, and `document_executor` for documents. Do not drop the custom `agent_type` merely to use `fork_turns="all"`; use a self-contained task with `fork_turns="none"` when necessary so the configured model and instructions are applied.
- Register real project capabilities in Harness once they exist; likely first candidates are `coverage` for `dotnet test`, `security-scan` for Codex Security, and `documentation-lookup` if an external doc tool is configured.
- Avalonia startup must not call database-opening commands automatically before the user enters a passphrase; otherwise SQLCipher flows can create an unusable plain SQLite file at the default path.
- Any UI that turns a selected personnel row into edit mode must expose an obvious clear-selection path back to create mode.
- If the app can create a local database file, it must also remember the last database path and provide an explicit open-existing-file picker; never persist the passphrase.
- Manual personnel entry should reuse official template metadata and `source_raw_json`; avoid adding separate DB columns unless fields need querying.
- In Avalonia Grid layouts, do not put a control and its content list in the same row with margin spacing; give filters and lists separate rows to avoid overlap under different font/scale settings.
- Treat `LOQ` as the proper name of the current Lenovo LOQ 15IRX9 working machine, not as a hardware-class or minimum-customer-device acronym; customer hardware is a separate validation dimension.
