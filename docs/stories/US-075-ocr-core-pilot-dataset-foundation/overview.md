# US-075 OCR Core Pilot Dataset Foundation

## Current Behavior

The local OCR lab has 16 previously reviewed CCCD person groups in an ignored
manifest, but scan/workbook conflicts mean they are not accepted ground truth.
It also has an aggregate exact-match evaluator. It does not yet prove an
explicit source-to-STT join, reviewed layout exclusions, person-level grouping
across different scan bytes, an exactly sized sealed cohort, partition-specific
review workbooks, or the required 50/24/6 two-layer review. The current corpus
is therefore preview material only and is not evaluation evidence.

## Target Behavior

Local, git-ignored tooling reads the official workbook without modifying it and
creates label candidates only through an explicit STT join. Unsupported layout
units are omitted only through an explicit reviewed exclusion.

The official-record owner/coordinator supplies additional real QNDB scans using
the same supported layout. Every person group must have an explicit reviewed
STT mapping and a matching authoritative official-workbook row. Dataset truth
uses an approved reconciliation-ledger value when workbook CCCD is blank,
invalid, or conflicts; otherwise it uses the valid matching workbook value.
Filename text, file ordinal, OCR output, fuzzy matching, and name matching may
not infer STT or truth. Missing, ambiguous, or unmatched STT fails closed and
makes the group ineligible. Tracked acquisition evidence contains aggregate
counts only, never PII.

A ledger override requires a complete approved resolution with normalized
`scan_reader_1`, `scan_reader_2`, and `official_record_owner` pairwise distinct
and confirmed out of band. The ledger is authoritative only for OCR dataset and
evaluation truth; it never mutates or replaces the official business record. A
group is eligible with explicit STT plus valid workbook truth or approved ledger
truth; unresolved cases are excluded.

Resolution evidence records reason category (`blank`, `invalid`, or `conflict`),
workbook snapshot digest, ledger version, approval state/time, and opaque
case/STT reference while raw values remain private. The ledger digest is SHA-256
of canonical ledger payload excluding any digest field and is stored once in the
companion manifest/seal, not inside resolution rows.

The dataset seal binds the source-inventory digest, workbook digest, ledger
version/digest, and precedence algorithm. Source inventory covers source byte
hashes, explicit STT mappings, layout dispositions, and dedupe/group membership.
Any source bytes, mapping, layout, grouping, workbook, ledger, or resolution
change invalidates candidates, sample, seal, reviews, and metrics and requires
regeneration/reapproval. Synthetic candidate tooling now implements the
precedence, canonical ledger/source-inventory bindings, and stale split/review
invalidation. Real reconciliation, authenticated approval, and approved dataset-
seal evidence remain pending.

Byte-identical scans are deduplicated by source SHA-256. All remaining scans
that map to one person/STT form one person group, so different-byte scans of the
same person cannot cross partitions. Operational intake requires at least 220
eligible real person groups remaining after hash dedupe, person/STT grouping,
layout rejection, reconciliation, encryption, and path gates. Collection
continues until that post-filter threshold is met. A pool below 220 stops before
seal; it is not relaxed to 200.
Sealing then deterministically chooses exactly 200. A conflict group is
pinned to train only after two people independently read its scan and the
person responsible for the record confirms the conclusion against the
authoritative official record. Before that resolution is approved, neither scan
nor workbook wins through guessing or inference.
The normalized identities of `scan_reader_1`, `scan_reader_2`, and
`official_record_owner` must be pairwise distinct. The scan readers may also be
primary/secondary dataset reviewers for that case; the owner may not. Missing
or overlapping roles fail closed and leave the case ineligible.
Incomplete or disputed groups remain outside the eligible cohort and all
partitions. Reconciliation outcomes stay in a local/private/git-ignored ledger;
the official workbook remains unchanged. The seal assigns exactly 120 train,
30 dev, and 50 holdout groups. Surplus eligible groups are buffer only and are
not assigned to a partition or included in metrics/holdout.

Train, dev, and holdout each receive a separate private review workbook. Every
confirmed label requires a primary human reviewer. A distinct secondary reviewer
checks all three target labels (`citizen_id`, `birth_date`, and `full_name`) for
all 50 holdout cases and exactly 24 of 120 non-conflict train cases plus 6 of 30
non-conflict dev cases. Conflict and already double-reviewed cases are excluded
from the train/dev sampling pool and cannot replace any of the required 24/6 cases. The
sample is selected deterministically from sealed case ids and partition before
labels or predictions are opened; the versioned algorithm, seed digest,
membership, and sample digest are persisted so identical inputs reproduce the
same sample. Missing, extra, or moved sample rows, sample tampering, or equal
normalized primary/secondary reviewers fail closed. A separate current-corpus
preview may be generated before the cohort gate, but it is marked non-evaluable
and the evaluator must reject it.

The data coordinator is the sole holdout custodian and ACL owner. Holdout
inputs/crops, row-level truth, predictions, review workbooks, and evaluation
outputs remain in a separate BitLocker/LUKS workspace area accessible
only to the custodian plus a time-bounded designated secondary reviewer for
review; no export/copy is allowed. The coordinator is primary reviewer and the
designated distinct human is secondary reviewer for `citizen_id`, `birth_date`,
and `full_name`. Technical/model owners and tuning operators have no row-level
holdout or diagnostic access before or after evaluation.

They submit a frozen manifest binding the per-OS bundle digests. Exactly one
atomic blinded evaluation event executes it once on Ubuntu 24.04 and once on
Windows 11 against identical sealed inputs, compares parity, then computes
aggregate metrics/pass-fail once. No retry, rerun, partial re-evaluation, per-OS
tuning feedback, or third execution is allowed. Any completed event with a
metric-gate failure, any interrupted event, or any bundle/digest change,
unauthorized access, ACL breach, copy, per-row disclosure, repeated evaluation,
diagnostic feedback, or other compromise retires all 50 cases. Retired cases
never enter train or `active_train`, and no row-level diagnostics/error analysis
is performed or released from them in this goal/release cycle. Only explicit
user approval may start a replacement cycle, which requires 50 fresh real cases
group-disjoint from every current or historical train, dev, `active_train`, and
holdout group. Evidence is aggregate-only without identities/private paths.
This gate is not yet implemented or proven by current story verification.

Evaluation reconciles every expected row exactly once. Missing or invalid
predictions remain in the denominator as exact-match failures and contribute to
CER; invalid confirmed labels fail the run. All local artifacts use strict text
cells, reject formulas, stay within an approved ignored root, and are written
atomically with private permissions in a BitLocker-protected Windows or
LUKS-protected Ubuntu/Linux mutable workspace. Before any write, destination
encryption preflight fails closed; no unencrypted temp/copy may be created. This
workspace boundary covers copied scans/pages/crops/temp, mutable maps/labels/
predictions, reconciliation/review XLSX, candidate ledgers, seal/manifests,
training data/checkpoints, and outputs/bundles.

## Downstream Canonical Exact Match

This model-evaluation contract does not determine US-075 completion, and its
executable proof is pending. Before metrics, the same versioned field
canonicalizer is applied separately to every confirmed label and prediction.
`citizen_id` accepts exactly 12 ASCII digits, preserves leading zeroes, and does
not remove spaces/separators or auto-correct. `birth_date` accepts only a valid
Gregorian date in exact canonical `dd/MM/yyyy` form with leading zeroes.

`full_name` is normalized to Unicode NFC, trimmed, has every whitespace run
collapsed to one ASCII space, and is uppercased while preserving Vietnamese
diacritics, hyphens, and token order. Accent stripping, fuzzy matching, and
spelling correction are forbidden. Exact match compares canonical outputs; an
invalid label fails evaluation, while an invalid prediction remains a mismatch.

The downstream review-only pilot passes its holdout gate only on exactly 50
cases when `citizen_id` exact match is at least `49/50`, `birth_date` exact
match is at least `48/50`, and canonical-normalized `full_name` exact match is
at least `45/50`; processing and path failures are zero; and row reconciliation
is exact with no missing row. Missing or invalid field predictions remain
mismatches and are not dropped. Aggregate CER is reported but is not a duplicate
pass gate. A pass does not allow automatic personnel writes; every result still
requires human review. This downstream gate does not determine US-075
completion.

The same blinded aggregate event must also pass the holdout utility gate. Each
target field must have 100% precision among outputs marked `Rõ`, using the
existing exact-match rule and canonical normalization for `full_name`; one
false `Rõ` fails the gate and retires all 50 holdout cases. On exactly 50 cases,
`Rõ` coverage is at least `40/50` `citizen_id`, `40/50` `birth_date`, and
`35/50` canonical-normalized `full_name`. Correct outputs marked
`Cần kiểm tra` do not count toward `Rõ` coverage. Only aggregate per-field
counts, precision, coverage, and pass/fail may leave the holdout area. This
downstream utility gate does not determine US-075 completion.

Original authoritative scans and the official workbook may remain in controlled
read-only storage outside the encrypted workspace without relocation or
source-volume-encryption evidence. They still require an approved path,
least-privilege read-only access, containment, applicable signature/type
validation, before/after workbook and source-inventory SHA-256, and no-write
proof. The workflow does not add custom file encryption or password-protected
XLSX, preserving LibreOffice openability. Validation
proves official-workbook hash stability, deterministic reruns, both platform
encryption gates, aggregate-only stdout/stderr, and git-ignore containment.

## Completion Gate

US-075 remains incomplete until all implementation checks pass and the sealed
cohort contains at least 200 real person groups with human-verified, nonblank
CCCD labels. Every label must have primary review, and all three target labels
must have distinct secondary review for all 50 holdout cases, exactly 24 of 120
non-conflict train cases, and exactly 6 of 30 non-conflict dev cases. The
current-corpus preview cannot satisfy any completion or model-readiness gate.

The 220-group intake threshold is an acquisition/eligibility buffer. It does
not raise or lower the separate completion gate of at least 200 verified,
nonblank, real CCCD labels in the sealed cohort.

None of the 16 conflict groups counts toward eligibility until both independent
scan reads, official-record-owner confirmation, and private-ledger recording
are complete. Normalized role identities must be pairwise distinct and confirmed
out of band; unresolved disagreement, missing roles, or role overlap fails
closed.

## Retention And Purge

The data coordinator owns retention/purge. The 90-day clock begins at the
recorded `superseded_at` for a dataset seal or model version. Project-controlled
OCR working artifacts and superseded bundles are in scope, including rendered
pages/temp crops, candidates, workspace mappings, reconciliation/review XLSX,
labels, predictions, seal/private manifests, and obsolete addon/model bundles
when applicable. Authoritative record-system scans and the official workbook
are never deleted.

Only aggregate non-PII tombstones remain. A second distinct human verifies zero
in-scope artifacts and no temp/backup residue. On BitLocker/LUKS SSDs, proof is
logical deletion plus absence/readback inventory, never a physical-overwrite or
secure-erase claim. Current plus at most one prior bundle is allowed only inside
the 90-day window; failed/partial purge blocks release and next data reuse.
Model/app bundle purge is downstream and does not determine US-075 completion.

## Downstream Fine-Tune Trigger

This does not determine US-075 completion. Pin the frozen baseline model,
runtime, configuration, deterministic preprocessing, and their digests, then
always run that exact candidate on all 30 dev cases first. Holdout opens for
exactly one deterministic frozen candidate only when `citizen_id` exact match is
`30/30`, `birth_date` exact match is at least `29/30`, canonical-normalized
`full_name` exact match is at least `27/30`, and the complete dev run has zero
missing or invalid predictions and zero processing failures. Before holdout,
deduplicate candidates with identical SHA-256 manifest digests, then rank every
distinct candidate passing all dev gates lexicographically by higher
`citizen_id` exact match, higher `birth_date` exact match, higher canonical-
normalized `full_name` exact match, lower aggregate CER, smaller total
uncompressed logical manifest bytes, smaller signed archive bytes, lower CPU
p95, then the lexicographically smaller SHA-256 manifest digest. Both size
values must meet their independent `1,500,000,000`-byte gates.
Freeze the one selected candidate, manifest digest, and manifest. Holdout
results evaluate only that candidate; they never select, rank, tune, or replace
a model. The metric definitions, any upstream weights, complete order, and
manifest digests are frozen before holdout and cannot change after holdout
results. A selected baseline skips fine-tuning. If it fails,
inspect dev mismatches: fix invalid crop/layout/
preprocessing cases with versioned deterministic preprocessing and rerun the
frozen baseline. Training must not hide preprocessing defects. Fine-tune only
remaining recognition errors on valid crops. Any model, runtime, configuration,
or preprocessing change invalidates prior dev results and holdout authorization,
binds new digests, and returns the changed candidate to the full dev gate.
Holdout access/reuse remains forbidden.

## Downstream Field Review Status

This does not determine US-075 completion. Every OCR field defaults to
`Cần kiểm tra`. `Rõ` is allowed only for a supported layout with a valid crop,
valid field format, and confidence meeting a field-specific threshold. For each
field, dev-only calibration selects the threshold that maximizes `Rõ` coverage
subject to 100% precision; an equal-coverage tie selects the higher threshold.
Before holdout, the selected thresholds must produce dev `Rõ` coverage of at
least `24/30` `citizen_id`, `24/30` `birth_date`, and `21/30` canonical-
normalized `full_name`. Freeze those thresholds with the selected model,
runtime, configuration, and preprocessing before holdout. Unsupported layouts,
invalid crops or formats, low confidence, and abstention remain `Cần kiểm tra`;
no manual override may promote them to `Rõ`. Product display, calibration
implementation, and enforcement are downstream model/UI work.

That downstream app always displays `citizen_id`, `birth_date`, and `full_name`.
Before committing a row, the user confirms every `Cần kiểm tra` field
separately; all fields still marked `Rõ` may be accepted with one row-level
confirmation. Editing a field clears its OCR status and confidence, changes its
provenance to `user-edited`, and requires reconfirmation. OCR never writes
automatically to personnel. These UI rules also do not determine US-075
completion.

## Downstream Supported-Layout Fingerprint

This does not determine US-075 completion. Approved supported-layout
fingerprints form a versioned frozen allowlist. A match requires
A4 portrait within 3% aspect-ratio tolerance, auto-rotation only in multiples
of 90 degrees, residual skew after deskew at most 3 degrees, and every required
landmark's horizontal and vertical offsets from its fingerprint position at
most 3% of page width and height, respectively. A3,
stitched, missing-landmark, and unknown layouts are rejected and require a
rescan. There is no force override; a new layout requires a separately validated
and released fingerprint before it can join the allowlist.

## Optional Active Learning

Only after the fine-tuning path is triggered and its initial dev evaluation,
exactly one optional downstream round
may create `active_train` with exactly 50 verified crop examples. Each example
is one `citizen_id` or `birth_date` crop from new/surplus real person groups
group-disjoint from every sealed 200 group and all prior partitions/holdouts.
Multiple fields from one active group are allowed, but total crops remain 50 and
no active group overlaps a sealed group.

The auxiliary manifest records source hash, STT, group id, field, crop digest,
label-review metadata, selection algorithm/version/seed, and `active_train`
digest. Every crop has primary review. One independent secondary reviewer,
distinct from the primary after identity normalization, reviews all exactly 50
crops and their field/label assignments. Missing review, equal normalized
reviewer identity, or review failure blocks execution and fails closed.

Active data is train-only and never enters dev, holdout, baseline comparison, or
release metrics. It changes neither the 220-to-200 selection nor 120/30/50 seal.
No current/old/retired holdout input, truth, or prediction may enter
`active_train`. Overlap, count other than 50, invalid label, tamper, or missing
required review fails closed. A second round needs a new user-approved release
cycle. Implementation/proof is downstream pending, not US-075 completion.

## Downstream Signed Package Lifecycle

This does not determine US-075 completion. Every offline-importable OCR package
uses a canonical all-file manifest listing each logical file's normalized
relative path, byte length, SHA-256 digest, role, and compatibility declaration.
The manifest has a detached RSA-PSS/SHA-256 signature. The app pins its trusted
public key and `key_id`; the private signing key remains offline. Unsigned or
invalid signatures, unknown keys, duplicate/unsafe paths, extra or missing
files, and size or digest mismatches fail closed.

Import is offline and signed-only. The app verifies the candidate in staging,
including compatibility and both size limits, runs its packaged self-test, and
atomically switches only after success. It keeps only the current package and
one signed compatible prior, subject to retention. Only the technical owner may
perform an audited rollback to that prior; rollback never bypasses or restores
invalid approvals.

The signed archive is at most `1,500,000,000` bytes, and independently the sum
of uncompressed logical manifest files is at most `1,500,000,000` bytes,
including model, runtime, configuration, layout data, licenses, and metadata.
No hidden first-run model download, installation, or cache warmup/population is
allowed; every required runtime byte is already a manifest-listed file.

## Downstream Pilot Gate

This gate does not determine US-075 completion. `LOQ` means the current Lenovo
LOQ 15IRX9 working machine, not a hardware class or minimum customer
specification. Before pilot release, CPU-only predictions on that LOQ must be
identical between Ubuntu 24.04 and Windows 11 using the same sealed/canonical
benchmark inputs. Canonical model, configuration, supported-layout fingerprint,
and canonicalizer identities must match. The OS-specific `win-x64` and
`linux-x64` runtime/RID bundles each have their own signed digest, and both
digests are bound into one release manifest; runtime binary digests need not be
identical. Each OS must meet p95 at or below 5 seconds per page, peak RAM at or
below exactly `4,000,000,000` bytes, and zero processing/path failures.

Each OS uses one fresh CPU-only process for the same canonical ordered 50 cases,
with no warmup run or discarded warmup case. A monotonic E2E timer starts before
each case's input read/render and ends only after normalized values, confidence,
status, and the complete structured result are produced; the first case includes
the first model load. Human UI/review time is excluded. Sort the 50 durations;
p95 is nearest-rank item 48. A failed, missing, or incompletely timed case
remains a failure and is not dropped, replaced, or retried.

For the whole run, sample at intervals no greater than 100 ms and sum the main
process plus every descendant's resident-set bytes on Ubuntu or working-set
bytes on Windows. Peak RAM is the maximum summed sample; external OS page cache
is excluded. Crash, a missing descendant, or incomplete telemetry fails the
run. Canonical Ubuntu and Windows result payloads must match byte-for-byte for
case order, field order, normalized values, status, confidence as integer
`0..10000`, layout, abstention, error codes, and aggregate metrics. Timing, RAM,
and hardware/OS/power-mode fingerprints are separate evidence.

Each actual customer machine separately must pass fully offline E2E on its real
OS/hardware under the same fresh-process timing, exact-byte RAM, telemetry, and
zero-failure protocol. LOQ proof cannot replace customer-machine acceptance;
customer proof does not redefine LOQ parity. The addon must satisfy both
independent `1,500,000,000`-byte package limits, and all data/security gates
remain unchanged.

The CPU-only pilot ships `win-x64` and `linux-x64` RID bundles. Add ARM64 only
when an actual customer requires it, using a separate ARM64 RID bundle that must
pass the full validation and that customer's acceptance. Every redistributed
dependency license must be MIT, BSD-2-Clause, BSD-3-Clause, Apache-2.0, ISC,
Python-2.0, or CC0; a model may instead have a verified commercial license that
permits offline redistribution. Unknown, research-only, noncommercial, GPL,
AGPL, SSPL, and licenses with unapproved obligations are blocked. A signed
release manifest binds the complete SBOM, license texts, required notices, and
bundle digests. The installed product performs no runtime downloads.

Pilot release also requires three normalized, out-of-band-confirmed,
pairwise-distinct humans: the data coordinator approves dataset/review/
reconciliation/retention-purge gates; the technical owner approves model
metrics, security, offline operation, addon integrity, LOQ parity, and every
customer-machine gate; and the final user/product owner approves automated UI
results and UAT. The reusable release manifest binds the dataset seal, model,
runtime, configuration, addon, app build, supported-layout fingerprints, each
RID bundle with its signed digest, and signed SBOM/license evidence. Each
per-customer deployment manifest
separately references that release digest and binds the customer machine's
evidence, acceptance, and approval. A new customer requires separate deployment
acceptance and approval without changing the release when the bound digests and
configuration are unchanged. Any change to a bound dataset seal, model, runtime,
configuration, addon, app build, supported-layout fingerprint, RID-bundle
identity/digest, or SBOM/license evidence invalidates the relevant approval and
creates a new release. Missing, expired, revoked, rejected, colliding, or
unbound approval blocks its release or deployment. Evidence stores only role,
status, timestamp, and manifest digest, with no PII or private paths. These
remain downstream gates, not US-075 completion gates.

For every customer-machine deployment, the technical owner approves
installation, bundle digest, fully offline E2E, p95, RAM, path, and security
evidence. The final user/product owner approves UAT on that exact machine. An
unchanged deployment inherits data-coordinator approval only through the bound
release and dataset digests. Any change to that release-bound set creates a new
release requiring fresh approvals from
all three release roles. This is downstream and does not determine US-075
completion.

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
