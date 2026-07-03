# Overview

## Current Behavior

CLI `import` stages, scans, backs up, commits, summarizes, and audits in one command. Rows can be skipped by errors or conflicts without a separate review step.

## Target Behavior

The app has a review gate path: stage and scan an import batch without committing personnel, show review counts, then require explicit confirmation to commit that staged batch.

## Affected Users

- Local pilot operator importing official Excel files.

## Affected Product Docs

- `docs/product/official-excel-template.md`

## Non-Goals

- Full Avalonia review screen.
- Per-field conflict merge.
- Changing the existing demo `import` command behavior.
