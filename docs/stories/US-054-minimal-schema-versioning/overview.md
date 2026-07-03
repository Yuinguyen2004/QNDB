# Overview

## Current Behavior

The app creates tables with `EnsureCreatedAsync`, but it does not record an application schema version or create a backup before future schema upgrades.

## Target Behavior

The app has a minimal schema version marker and a migration runner. Opening an older file-backed database creates a `BEFORE_MIGRATION` backup before updating the schema version.

## Affected Users

- Local pilot operator.

## Affected Product Docs

- `docs/product/official-excel-template.md`

## Non-Goals

- Full EF migration scaffolding.
- Multi-version migration chains beyond the current pilot schema marker.
- UI for migration progress.
