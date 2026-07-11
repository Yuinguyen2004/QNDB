# 0010 OCR Core Pilot Validation Gates

Date: 2026-07-11

## Status

Accepted

## Context

The OCR pilot uses local scans and an official personnel workbook containing
sensitive records. A file-level random split can leak one person across
partitions when the same form was scanned more than once with different bytes.
Spreadsheet coercion can damage identifiers, weak joins can silently lose rows,
and evaluators that drop missing or invalid predictions can overstate accuracy.

The current corpus and 16 previously verified CCCD groups are useful inputs but
do not satisfy a release-quality cohort or independent holdout review. The user
therefore approved one validation architecture before dataset implementation
continues.

## Decision

All PII-bearing OCR dataset work remains local, private, and git-ignored. The
official workbook is an explicitly supplied read-only input whose SHA-256 is
captured before and after each use.

Source-to-person identity is established only by an explicit reviewed STT join.
Unsupported layout units require an explicit reviewed exclusion. Identical
source bytes deduplicate by SHA-256, then all different-byte scans sharing one
person/STT are grouped before selection and partitioning.

Sealing requires at least 200 eligible real person groups and deterministically
selects exactly 200. The existing 16 verified CCCD groups are included and
pinned train-only. The final group counts are exactly 120 train, 30 dev, and 50
sealed holdout.

Train, dev, and holdout use separate review workbooks. A current-corpus preview
is a separate non-evaluable artifact and cannot satisfy a seal, metric, or
completion gate. All protected workbook values use strict text types; formulas
are neither emitted nor accepted. Generated outputs stay within the approved
ignored root and are written atomically with private permissions.

Human verification is independent of artifact generation. Every confirmed
label requires primary review. Every holdout label requires a secondary review
by a different person. Reviewer names stored in XLSX are self-declared audit
metadata rather than authenticated identities, so the distinct-human fact and
final approval are confirmed out of band. Invalid confirmed labels fail. US-075 cannot complete
until at least 200 real CCCD labels are nonblank, valid, and human verified and
every holdout label has complete two-layer review.

Evaluation reconciles the expected sealed case ledger exactly. Duplicate or
unexpected prediction rows fail. Missing and invalid predictions remain in the
denominator as exact-match failures and contribute to CER. Aggregate output may
contain counts and digests, but no raw values, reviewer identities, filenames,
or private paths.

## Alternatives Considered

1. Split by source hash only. Rejected because different-byte scans can still
   belong to one person and leak across partitions.
2. Infer identity from filenames or OCR text. Rejected because only the reviewed
   official STT join is sufficiently explicit and auditable.
3. Use every available record or variable partition sizes. Rejected because
   model comparisons require a deterministic exact cohort and fixed counts.
4. Randomize on each run. Rejected because membership and metrics would not be
   reproducible.
5. Put all partitions in one workbook. Rejected because it increases accidental
   holdout exposure and weakens partition-specific reconciliation.
6. Treat the current corpus as evaluation evidence. Rejected because it does
   not yet meet the eligible-group and human-review gates.
7. Accept one reviewer for holdout. Rejected because holdout ground truth needs
   independent confirmation.
8. Drop missing/invalid predictions or ignore invalid confirmed labels. Rejected
   because either behavior inflates or corrupts metrics.
9. Edit the official workbook in place. Rejected because the official record is
   a read-only source of truth, not an OCR review surface.

## Consequences

Positive:

- Person-level leakage is prevented across train, dev, and holdout.
- Cohort membership, assignments, row counts, and metrics are reproducible.
- Spreadsheet and formula hazards cannot silently alter reviewed ground truth.
- Metric denominators include prediction failures rather than rewarding missing
  output.
- The official workbook and raw PII remain outside tracked evidence.

Tradeoffs:

- The story remains open until enough eligible real groups and human reviewers
  are available.
- The 16 known groups reduce the newly selected train capacity to 104 groups.
- Separate workbooks and two-layer holdout review add manual operational work.
- Any mapping, grouping, label, or seal correction requires regeneration and
  re-verification instead of an in-place shortcut.

## Verification Rules

- Prove the official-workbook SHA-256 is unchanged before/after success and
  failure paths.
- Prove at least 200 eligible real groups, exact deterministic selection of 200,
  exact 120/30/50 assignments, and all 16 pins train-only.
- Prove byte-hash dedupe and STT/person grouping prevent every cross-partition
  duplicate, including different-byte rescans.
- Prove exact case-row reconciliation across seal, partition workbooks, reviews,
  predictions, and metrics.
- Prove every label has primary review, every holdout label has a distinct
  secondary review with out-of-band coordinator confirmation, and invalid
  confirmed labels fail.
- Prove missing/invalid predictions are exact mismatches and contribute to CER.
- Prove strict text/formula safety, private atomic writes, ignored-root
  containment, deterministic reruns, and LibreOffice openability.
- Prove captured stdout/stderr and tracked diffs contain no raw PII or private
  paths, and every generated artifact is ignored by git.
- Reject evaluation of the current-corpus preview.

## Follow-Up

- Keep US-075 planned until implementation proof and the human-review completion
  gates are both satisfied.
- Record only aggregate, non-PII evidence in the story after verification.
