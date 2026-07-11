# Exec Plan

## Goal

Create verified local CCCD labels and prove aggregate exact-match evaluation.

## Scope

In scope:

- Prepared run `20260708-170558` CCCD rows.
- A local-only preview, backup, and manifest update.
- Minimal aggregate exact-match support in the existing benchmark.

Out of scope:

- Workbook mutation, model training, product integration, or cloud upload.

## Risk Classification

Risk flags:

- Audit/security: labels contain personal identifiers.
- Existing behavior: benchmark summaries change when labels exist.
- Weak proof: current run has no exact-match ground truth.

Hard gates:

- Sensitive data must stay in ignored local files and out of logs.

## Work Phases

1. Inspect the manifest, source mapping, evaluator, and workbook read-only.
2. Generate an aggregate-only preview and isolate ambiguous rows.
3. Verify labels locally and back up the manifest.
4. Apply labels and the smallest evaluator change.
5. Run self-test, benchmark, privacy, and diff checks.
6. Update story evidence, task review, matrix, and trace.

## Stop Conditions

Pause for human confirmation if:

- A crop cannot be mapped or visually verified without guessing.
- Any step would overwrite the official workbook or delete local data.
- Exact-match proof would require printing raw identifiers.
