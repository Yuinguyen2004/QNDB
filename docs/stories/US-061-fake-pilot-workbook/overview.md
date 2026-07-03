# Overview

## Current Behavior

Pilot smoke and demos still depend on the local official workbook, which contains personnel-like data and must not be packaged or shown in screenshots.

## Target Behavior

The project can generate a deterministic fake workbook from the official template for training, validation, duplicate/conflict review, and package smoke. The generated workbook preserves the official template structure while clearing real data rows before writing fake rows.

## Affected Users

- Single local pilot operator.
- Agent/package workflow.

## Affected Product Docs

- `docs/product/official-excel-template.md`

## Non-Goals

- No synthetic data for every sheet field.
- No probabilistic fake data generator.
- No committed copy of the official workbook.
