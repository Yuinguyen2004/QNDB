# Agent Instructions

## Product Status

Read [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md) before changing product
scope claims. It is the concise current-state authority; `SPEC_v0.3.md` and
`DB_SCHEMA_v0.2.md` remain historical design input.

OCR is lab-only. Do not run governed real data, train a release model, or add
OCR to the app until the open US-075 encryption, source, cohort, review, and
custody gates have evidence.

<!-- HARNESS:BEGIN -->
## Harness

This repo uses Harness. Before work, read:

- `README.md`
- `docs/HARNESS.md`
- `docs/FEATURE_INTAKE.md`
- `docs/ARCHITECTURE.md`
- `docs/CONTEXT_RULES.md`
- `docs/TOOL_REGISTRY.md`
- `scripts/bin/harness-cli query matrix` on macOS/Linux, or `.\scripts\bin\harness-cli.exe query matrix` on Windows

Use the Rust Harness CLI at `scripts/bin/harness-cli` on macOS/Linux or
`scripts/bin/harness-cli.exe` on Windows as the main operational tool. Before a
step that could use an external tool, run `scripts/bin/harness-cli query tools
--capability <name> --status present` to see what is equipped; an absent
capability is a clean skip.
<!-- HARNESS:END -->
