# Design

## Domain Model

- **Source artifact:** one local scan identified by SHA-256. Byte-identical
  artifacts deduplicate before cohort selection.
- **Reviewed mapping:** an explicit local record connects each included
  `doc_id`/page/side to one official-workbook STT. An unsupported layout is
  excluded only by a reviewed record with disposition and reason.
- **Person group:** every source artifact mapped to the same STT belongs to one
  group, including different-byte rescans. Selection, pinning, partitioning,
  sealing, and counts operate on this group rather than on files or pages.
- **Eligible group:** a real, non-synthetic person group with resolved source
  containment, one unambiguous STT join, no unresolved hash/person conflict,
  and no unreviewed layout disposition.
- **Candidate cohort:** exactly 200 eligible person groups. It includes the 16
  existing verified CCCD groups and 184 other groups chosen by deterministic
  ranking from the eligible pool.
- **Sealed split:** immutable group-level assignments of exactly 120 train, 30
  dev, and 50 holdout groups. The 16 pinned groups are always train-only.
- **Review row:** one opaque case id, person group, target field, candidate,
  confirmed label, partition, primary review metadata, and holdout secondary
  review metadata.
- **Reviewed exclusion:** an explicit non-evaluable ledger row; it is never a
  silently missing candidate or label.

The target fields are `citizen_id`, `birth_date`, and `full_name`. Confirmed
labels use canonical text rules: CCCD is exactly 12 ASCII digits, birth date is
an exact valid `DD/MM/YYYY` string, and full name is nonblank normalized Unicode
text. A confirmed label that fails its field rule invalidates the run.

## Application Flow

```text
approved local sources + reviewed STT map/exclusions + predictions
  -> containment checks and source SHA-256 inventory
  -> read-only official-workbook join with before hash
  -> byte-hash dedupe, then person/STT grouping
  -> eligible group ledger and 16 train-only pins
  -> deterministic exact-200 cohort selection
  -> sealed 120 train / 30 dev / 50 holdout assignment
  -> separate private train/dev/holdout review workbooks
  -> primary review everywhere + distinct secondary holdout review
  -> exact row reconciliation
  -> aggregate exact-match and CER
  -> official-workbook after hash and privacy proof
```

Before the cohort gate passes, the candidate path may instead write one
`preview` workbook. Preview metadata is distinct from a seal, contains no valid
partition assignment, and is rejected by evaluation.

## Grouping And Split Invariants

1. Resolve source paths within the approved source root and hash source bytes.
2. Validate every included page/side against exactly one reviewed STT mapping.
3. Apply only explicit reviewed layout exclusions; do not infer or silently
   drop an exclusion.
4. Collapse byte-identical source hashes, then merge all hashes sharing one STT
   into one person group.
5. Fail if one source hash maps to conflicting STTs or if mapping/grouping is
   otherwise ambiguous.
6. Require at least 200 eligible real person groups. Verify all 16 pinned groups
   exist exactly once, then deterministically rank eligible unpinned groups and
   choose the first 184.
7. Assign the 16 pins plus 104 selected groups to train, the next 30 to dev, and
   the final 50 to holdout. No page, file, hash, or person group may cross.
8. Persist the cohort algorithm/version, seed digest, candidate digest, group
   membership, row order, and split digest in the private seal. Prove the
   official-workbook digest separately before and after every read. Changing
   any input requires a new seal rather than an in-place mutation.
9. Repeating the same canonical inputs and seed must reproduce the same 200
   groups, assignments, opaque ids, row order, and seal digest.

## Interface Contract

`tools/ocr-paddle/review_benchmark.py` provides candidate generation,
`seal-split`, partition-specific `review-xlsx`, non-evaluable `preview-xlsx`,
and `evaluate` operations plus a synthetic self-test.

Commands fail closed on path escape, a non-ignored output, overwrite, workbook
mutation, formula cells, non-text protected fields, missing/duplicate mappings,
unreviewed exclusions, hash/STT conflicts, missing pins, insufficient eligible
groups, split/digest mismatch, row mismatch, invalid confirmed labels, or
incomplete reviewer metadata.

Every PII-bearing generated artifact and mutable input such as maps, labels,
predictions, and review workbooks must resolve inside the approved ignored local
root. Source scans resolve inside their approved read-only source root. The
explicit official workbook path must be local, git-ignored, opened read-only,
and byte-hashed before and after use.

## Data Model

No database or official workbook change. Candidate ledgers, reviewed
exclusions, source hashes, person groups, seal, seed, predictions, review
workbooks, and metrics remain in ignored local OCR data paths.

Train, dev, and holdout use separate workbooks. Each workbook carries partition
and seal metadata and contains exactly the expected case rows for that
partition. A preview workbook carries `preview` metadata and cannot be accepted
as train, dev, or holdout.

All identifiers, dates, names, candidates, labels, reviewer ids, timestamps,
digests, and control values are explicit text cells. The writer emits no
formulas, formula-like user text remains a text value, and the reader rejects
any formula cell or unexpected typed value in protected columns.

Outputs are built as owner-private temporary files inside the destination root,
flushed, and atomically published without overwriting an existing artifact.
Temporary files are removed on failure. On POSIX, directories are owner-only
and PII-bearing files are mode `0600`.

## Review And Evaluation Rules

- Every expected sealed case appears exactly once in its partition workbook.
  Extra, duplicate, moved, or missing cases fail reconciliation.
- Every confirmed train, dev, and holdout label has a primary reviewer id and
  timestamp. Reviewer identity is normalized only for equality checks.
- Every holdout label has a secondary reviewer id and timestamp, and the
  secondary reviewer must differ from the primary reviewer.
- Reviewer ids in the XLSX are self-declared audit metadata. String inequality
  prevents an accidental same-name entry but does not authenticate a person;
  distinct-human review and final approval are verified out of band.
- An exclusion is explicit and reviewed; it cannot masquerade as a blank label.
- Invalid confirmed labels fail before metrics. They are not ignored or removed
  from a denominator.
- The evaluator left-joins predictions onto the complete confirmed-label
  ledger. Duplicate or unexpected prediction keys fail. Missing predictions
  are represented as empty predictions; invalid predictions remain failures.
- Missing and invalid predictions count as exact-match mismatches and contribute
  character edits to CER. They are never filtered out.
- CER is the total character edit distance divided by total confirmed-label
  characters for the field. Metrics are aggregate by field/partition and never
  expose row values.
- A sealed cohort is not complete until all 200 CCCD labels are nonblank, valid,
  real, and primary verified, and every holdout label has distinct secondary
  review confirmed by the external review process.

## UI / Platform Impact

None in the product app. LibreOffice must open each train, dev, holdout, and
preview workbook without repair or formula prompts. Windows runtime proof
remains outside this dataset-foundation story.

## Observability

Tracked evidence and both stdout and stderr contain aggregate counts, digests,
generic error categories, and validation results only. They never contain STT,
source filenames, names, CCCD values, birth dates, OCR candidates, reviewed
labels, reviewer ids, or private paths.

## Alternatives Considered

1. Reusing one CSV or workbook for all partitions was rejected because text
   coercion can damage identifiers and a combined workbook exposes holdout
   labels during development.
2. Inferring identity from filenames or OCR text was rejected; only the
   reviewed explicit STT mapping is accepted.
3. Splitting by file hash alone was rejected because different-byte scans can
   still belong to the same person. Person/STT grouping is the split boundary.
4. Using every available record or variable split sizes was rejected because
   comparisons require an exact deterministic 200-person cohort and fixed
   120/30/50 partitions.
5. Allowing the 16 verified groups into dev/holdout was rejected because those
   labels have already influenced development; they are train-only.
6. Treating the current corpus as evaluation evidence was rejected because it
   does not yet satisfy the exact cohort and human-review completion gates.
7. Dropping missing/invalid predictions or invalid labels was rejected because
   it inflates metrics. Prediction failures remain metric failures; invalid
   confirmed labels stop evaluation.
