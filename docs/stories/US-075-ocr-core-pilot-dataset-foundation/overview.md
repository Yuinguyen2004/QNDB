# US-075 OCR Core Pilot Dataset Foundation

## Current Behavior

The local OCR lab has 16 human-verified CCCD person groups in an ignored
manifest and an aggregate exact-match evaluator. It does not yet prove an
explicit source-to-STT join, reviewed layout exclusions, person-level grouping
across different scan bytes, an exactly sized sealed cohort, partition-specific
review workbooks, or two-layer holdout review. The current corpus is therefore
preview material only and is not evaluation evidence.

## Target Behavior

Local, git-ignored tooling reads the official workbook without modifying it and
creates label candidates only through an explicit STT join. Unsupported layout
units are omitted only through an explicit reviewed exclusion.

Byte-identical scans are deduplicated by source SHA-256. All remaining scans
that map to one person/STT form one person group, so different-byte scans of the
same person cannot cross partitions. Sealing requires at least 200 eligible real
person groups, deterministically chooses exactly 200, pins the existing 16
verified CCCD groups to train, and assigns exactly 120 train, 30 dev, and 50
sealed holdout groups.

Train, dev, and holdout each receive a separate private review workbook. Every
confirmed label requires a primary human reviewer; every holdout label also
requires a distinct secondary reviewer. A separate current-corpus preview may
be generated before the cohort gate, but it is marked non-evaluable and the
evaluator must reject it.

Evaluation reconciles every expected row exactly once. Missing or invalid
predictions remain in the denominator as exact-match failures and contribute to
CER; invalid confirmed labels fail the run. All local artifacts use strict text
cells, reject formulas, stay within an approved ignored root, and are written
atomically with private permissions. Validation proves official-workbook hash
stability, deterministic reruns, LibreOffice openability, aggregate-only
stdout/stderr, and git-ignore containment.

## Completion Gate

US-075 remains incomplete until all implementation checks pass and the sealed
cohort contains at least 200 real person groups with human-verified, nonblank
CCCD labels. Every label must have primary review, and every holdout label must
also have a distinct secondary review. The current-corpus preview cannot satisfy
any completion or model-readiness gate.

## Affected Users

- Local OCR benchmark maintainer.
- Human label reviewer.

## Affected Product Docs

- `tools/ocr-paddle/README.md`
- `docs/product/official-excel-template.md`

## Non-Goals

- Training or selecting the release OCR model.
- Restoring OCR in the product app.
- Editing the official workbook or committing real labels, crops, paths, or
  predictions.
- Treating STT, filenames, OCR text, or workbook values as terminal evidence.
- Treating the current corpus preview as an evaluable partition.
- Weakening the exact 200-person cohort, pinned-train, or human-review gates.
