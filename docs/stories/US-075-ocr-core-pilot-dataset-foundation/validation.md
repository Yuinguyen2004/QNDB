# Validation

## Proof Strategy

Prove that the local workflow cannot mutate or expose official/personnel data,
cannot leak one person across partitions, cannot seal anything except the exact
deterministic 200-person cohort, and cannot inflate metrics by losing rows or
discarding prediction failures. Human review is a separate completion gate from
successful artifact generation.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Strict text normalization, formula rejection, reviewed mapping/exclusion validation, hash dedupe, person/STT grouping, opaque ids, exact deterministic selection, 16 pins, 120/30/50 counts, row reconciliation, mismatch/CER accounting, digest tamper, overwrite/path refusal |
| Integration | Read-only official Sheet-1 join, before/after workbook hash, local candidate and exclusion ledgers, separate partition workbooks, preview rejection, exact aggregate metrics |
| E2E | Candidate -> insufficient-cohort refusal or preview -> exact-200 seal -> three review workbooks -> primary/two-layer holdout review -> evaluation |
| Platform | Python checks, owner-private output, atomic replacement behavior, and LibreOffice openability without repair on Ubuntu 24.04 |
| Performance | Record aggregate current-corpus candidate/workbook runtime only; no performance completion threshold |
| Logs/Audit | Stdout/stderr privacy scan, no raw paths/values, ignored-root containment, `git check-ignore` proof, and tracked diff scan |

## Fixtures

- Synthetic ignored roots with more than 200 real-shaped person groups, the 16
  train-only pins, one byte-identical duplicate, different-byte scans sharing
  one STT, one reviewed layout exclusion, and no real PII.
- Synthetic official workbook, mappings, predictions, labels, formula cells,
  path escapes, row tampering, reviewer metadata, and seed changes created by
  `--self-test`.
- Missing and field-invalid predictions plus invalid confirmed labels, so the
  metric and fail-closed rules are executable.
- Ignored current OCR run and official workbook for aggregate-only preview and
  immutability proof. Current real values and paths are never copied into
  commands, tracked files, or logs.

## Commands

```text
python3 -m py_compile tools/ocr-paddle/review_benchmark.py
.ocr-paddle-venv/bin/python tools/ocr-paddle/review_benchmark.py --self-test
git diff --check
```

Current-corpus, LibreOffice, privacy, and `git check-ignore` commands run only
against opaque local paths. Record their aggregate result and exit status, not
the private command arguments or row values.

## Acceptance Gates

### Input And Privacy

- [ ] Every generated PII artifact and mutable PII input resolves inside the
  approved ignored local root; every generated artifact passes
  `git check-ignore`.
- [ ] Source paths resolve inside the approved source root, and path traversal
  or symlink escape fails.
- [ ] Output is owner-private, temporary output stays in the destination root,
  successful writes are atomic, and existing files are not overwritten.
- [ ] Captured stdout and stderr from success and failure paths contain only
  aggregate counts, digests, and generic errors. Synthetic canaries and local
  secret-value scans prove no PII or private path leakage.
- [ ] No generated label, candidate, prediction, review workbook, source index,
  or seal appears in the tracked diff.

### Official Workbook And XLSX Safety

- [ ] SHA-256 of the official workbook is byte-identical before and after every
  candidate and preview run, including failure paths.
- [ ] The official workbook is opened read-only and no generated workbook is
  written to its path.
- [ ] Protected workbook values are text cells, leading zeroes survive a
  round-trip, formula cells are rejected, and formula-like text is not executed.
- [ ] Train, dev, holdout, and preview workbooks each open in LibreOffice without
  repair, warning, or formula prompt and preserve their partition metadata.

### Cohort And Seal

- [ ] Sealing fails with fewer than 200 eligible real person groups.
- [ ] With more than 200 eligible groups, the fixed inputs/seed select exactly
  200 groups and rerun to the same group membership, opaque ids, row order,
  assignments, and seal digest.
- [ ] The exact assignment is 120 train, 30 dev, and 50 holdout person groups.
- [ ] All 16 existing verified CCCD groups are present exactly once and are
  train-only.
- [ ] Byte-identical scans deduplicate, all different-byte scans sharing an STT
  stay in one group, and no hash/person/STT appears across partitions.
- [ ] Mapping ambiguity, unreviewed layout omission, candidate or seed tamper,
  or split mutation invalidates the seal.

### Review Completion

- [ ] The sealed expected-case ledger reconciles exactly to each partition
  workbook: no missing, extra, duplicate, or moved rows; reviewed exclusions
  remain explicit ledger entries.
- [ ] Every confirmed label has a primary reviewer and valid timestamp.
- [ ] Every holdout label has a secondary reviewer and timestamp, and normalized
  primary and secondary reviewer identities differ.
- [ ] The reviewer coordinator confirms out of band that primary and secondary
  holdout approvals came from different humans; workbook strings alone are not
  treated as authenticated identity proof.
- [ ] Any invalid confirmed CCCD, birth date, or full-name label fails the run.
- [ ] At least 200 real CCCD labels are nonblank, valid, and human verified.
- [ ] US-075 remains incomplete until all holdout labels have two-layer review.

### Evaluation

- [ ] Evaluation uses the full confirmed-label ledger; duplicate or unexpected
  prediction rows fail reconciliation.
- [ ] A missing prediction is retained as an empty prediction, counts as an
  exact mismatch, and contributes its full edit distance to CER.
- [ ] An invalid prediction remains an exact mismatch and contributes character
  edits to CER rather than being dropped.
- [ ] Field-level verified count, exact matches/mismatches, and CER reconcile to
  the expected row ledger without exposing row values.
- [ ] The evaluator rejects a current-corpus preview and any workbook whose
  partition or seal metadata does not match.

## Acceptance Evidence

Tooling proof completed on 2026-07-11:

- `py_compile`, the synthetic self-test, independent fail-closed review, and
  `git diff --check` passed.
- The synthetic proof covers deterministic 120/30/50 assignment, exact 16
  train-only pins, split-swap rejection, path and symlink containment, formula
  safety, private output, two-reviewer holdout checks, exact row reconciliation,
  invalid-label failure, and invalid-prediction CER.
- The official workbook streamed read-only with 299 unique STTs and 156 valid
  12-digit CCCDs. Its SHA-256 remained
  `c61e1a32c5a955f1adeff0c14c27c9e0d8de73c618801d52bbd6110183cebe31`.
- The local mapping inventory has 20 included units and one explicit A3 layout
  exclusion. Final candidate generation then stopped fail-closed: among the 16
  prior verified CCCD groups, eight disagree with valid official references
  and eight have blank or invalid official references. No v2 candidate,
  preview, split, or metric artifact was created from that conflict.
- The private root and generated files are mode `0700` and `0600`; git-ignore,
  path/symlink, aggregate stdout/stderr privacy, and no-partial-output checks
  passed.
- LibreOffice round-tripped the non-evaluable preview with no stderr or repair,
  and the repository regression suite passed `137/137`.
- The final Codex Security working-tree diff scan covered the OCR review tool
  and produced zero reportable findings. Formula-leading CSV values are now
  neutralized before persistence; reviewer strings are explicitly procedural,
  self-declared metadata with out-of-band human confirmation.

Pending manual STT/truth resolution, at least 200 eligible real person groups,
primary review of all labels, and distinct secondary holdout review. The story
cannot be marked complete from synthetic proof or the earlier non-evaluable
preview.
