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
- Register real project capabilities in Harness once they exist; likely first candidates are `coverage` for `dotnet test`, `security-scan` for Codex Security, and `documentation-lookup` if an external doc tool is configured.
