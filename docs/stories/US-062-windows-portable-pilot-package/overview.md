# Overview

## Current Behavior

`scripts/demo-package.sh` publishes a generic demo folder that does not target Windows, does not include the fake pilot workbook, and still tells operators to use the real official workbook.

## Target Behavior

The project can build a Windows `win-x64` pilot package containing the desktop app, CLI, fake training workbook, manifest, smoke commands, and a Vietnamese operator README.

## Affected Users

- Single local pilot operator.
- Handoff/package workflow.

## Affected Product Docs

- `docs/DEMO.md`

## Non-Goals

- No installer/MSI.
- No code signing.
- No cloud updater.
