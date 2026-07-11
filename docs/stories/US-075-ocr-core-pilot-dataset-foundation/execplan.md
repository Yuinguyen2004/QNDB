# Exec Plan

## Goal

Build the smallest safe local dataset-review and sealed-evaluation foundation
for the three-field OCR pilot.

## Scope

In scope:

- Keep source scans, mappings, labels, predictions, and generated workbooks
  local, private, and git-ignored.
- Hash the official workbook before and after every candidate/preview operation
  and treat it as read-only.
- Join sources to official rows only through an explicit reviewed STT map;
  record unsupported layouts as reviewed exclusions rather than silently
  dropping them.
- Deduplicate identical source bytes by SHA-256, then group every different-byte
  scan sharing one person/STT before selection or partitioning.
- Require at least 200 eligible real person groups and deterministically select
  exactly 200: the existing 16 verified CCCD groups plus 184 deterministically
  ranked eligible groups.
- Pin all 16 existing verified groups to train and assign the exact cohort as
  120 train, 30 dev, and 50 sealed holdout groups.
- Generate separate train, dev, and holdout review workbooks plus a visibly
  non-evaluable current-corpus preview workbook.
- Require primary human verification on every confirmed label and a distinct
  secondary human verification on every holdout label.
- Reconcile the sealed case ledger, review rows, and prediction rows exactly;
  count missing or invalid predictions as mismatches and in CER.
- Enforce strict text types, formula rejection, atomic/private output,
  ignored-root containment, deterministic reruns, LibreOffice openability, and
  aggregate-only stdout/stderr.

Out of scope:

- Model training, app integration, addon packaging, and Windows runtime proof.
- Generating, guessing, or approving human labels.
- Editing the official workbook or copying real values into tracked evidence.
- Evaluating the current corpus before the exact cohort and review gates pass.

## Risk Classification

Risk flags:

- Personnel identifiers and birth/name ground truth.
- Read access to the official workbook and customer scans.
- Different source bytes may still represent one person, so source-only
  splitting can leak identity across partitions.
- Holdout exposure, join shrinkage, or dropped prediction failures can inflate
  release metrics.

Hard gates:

- Every PII-bearing generated artifact resolves inside the approved ignored
  root and remains ignored by git.
- The official workbook SHA-256 is identical before and after each read.
- Every included source has one explicit STT mapping; every excluded layout has
  an explicit reviewed exclusion; ambiguity or silent omission fails.
- Duplicate source hashes collapse within one person group, and one STT/person
  group can appear in only one partition regardless of source-byte differences.
- Sealing fails below 200 eligible real person groups and always produces
  exactly 200 groups with counts 120/30/50.
- All 16 existing verified CCCD groups are present and train-only.
- Every confirmed label has complete primary review metadata; every holdout
  label has complete secondary metadata from a different reviewer.
- US-075 cannot complete below 200 human-verified nonblank real CCCD labels or
  before two-layer review covers every holdout label.
- Invalid confirmed labels, formula cells, duplicate/unexpected rows, seal
  tampering, path escape, or workbook mutation fail closed.
- Missing and invalid predictions are never dropped from exact-match or CER.
- Raw values never enter tracked files or terminal summaries.

## Work Phases

1. Inventory local sources, capture hashes, validate explicit STT mappings, and
   record reviewed layout exclusions without emitting values.
2. Build the person-group ledger, deduplicate source hashes, verify the 16
   train-only pins, and refuse unresolved identity/grouping conflicts.
3. When at least 200 eligible real groups exist, deterministically select the
   exact 200-person cohort and seal the 120/30/50 group assignments.
4. Generate partition-specific review workbooks with strict text cells and
   private atomic writes; generate the current-corpus preview separately.
5. Complete primary review for every label and distinct secondary review for
   every holdout label; fail rather than accept invalid confirmed labels.
6. Evaluate through exact row reconciliation, retaining missing/invalid
   predictions as failures in exact match and CER.
7. Run deterministic, workbook-integrity, LibreOffice, privacy, ignore, and
   containment proof before recording aggregate evidence.
8. Keep US-075 open until at least 200 real CCCDs are nonblank and human
   verified and the holdout has complete two-layer review.

## Stop Conditions

Pause rather than weaken proof if:

- An STT mapping or layout disposition is missing, duplicated, ambiguous, or
  unreviewed.
- A path escapes the approved local root, a generated artifact is not ignored,
  or output cannot be written atomically/private.
- One source hash maps to conflicting people, or one person/STT group would
  cross partitions.
- Any of the 16 pinned groups is missing, duplicated, or assigned outside
  train.
- Fewer than 200 eligible real person groups exist, or the exact 120/30/50
  assignment cannot be reproduced.
- A reviewer would need to guess a label.
- Primary review is incomplete, holdout secondary review is incomplete or uses
  the same reviewer, or fewer than 200 CCCDs are nonblank and verified.
- Row reconciliation is not exact, a confirmed label is invalid, or a missing
  or invalid prediction would be excluded from metrics.
- Any operation would modify the official workbook, expose raw PII, or treat a
  preview workbook as evaluable.
