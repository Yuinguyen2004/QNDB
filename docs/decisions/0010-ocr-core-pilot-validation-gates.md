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

The current corpus and 16 previously reviewed CCCD groups are useful inputs,
but scan/workbook conflicts mean they are not ground truth until reconciliation
completes. They do not satisfy a release-quality cohort or independent holdout
review.

## Decision

The project-controlled mutable OCR workspace remains local, private,
git-ignored, and stored on an OS-encrypted volume: BitLocker on Windows or LUKS
on Ubuntu/Linux. This covers every copy or artifact written there, including
copied scans/pages/crops/temp files, mutable maps/labels/predictions,
reconciliation ledger/review XLSX, candidate ledgers, seal/manifests, training
data/checkpoints, and outputs/bundles. Before any write, destination-workspace
encryption preflight fails closed; no unencrypted temporary file or copy may be
created.

Original authoritative record-system scans and the official workbook may remain
in existing controlled read-only storage outside the encrypted workspace. They
do not require relocation or source-volume-encryption evidence. Each original
still requires an explicit approved path, least-privilege read-only access,
path/symlink containment, signature/type validation as applicable, before/after
SHA-256 for the workbook and source inventory, and proof of no writes.

Source-to-person identity is established only by an explicit reviewed STT join.
Unsupported layout units require an explicit reviewed exclusion. Identical
source bytes deduplicate by SHA-256, then all different-byte scans sharing one
person/STT are grouped before selection and partitioning.

The official-record owner/coordinator supplies additional real QNDB scans with
the same supported layout. Every person group requires an explicit reviewed STT
mapping and a matching authoritative official-workbook row. Dataset truth then
follows the approved precedence below. Filename text, file ordinal, OCR output,
fuzzy matching, and name matching may not infer STT or truth. A missing,
ambiguous, or unmatched STT fails closed and makes the group ineligible. Only
aggregate acquisition counts may be recorded; no PII is written to tracked
evidence.

### Dataset Truth Authority

For each explicit reviewed STT, dataset truth uses the approved reconciliation-
ledger value when the workbook CCCD is blank, invalid, or conflicts with the
approved resolution; otherwise it uses the valid matching official-workbook
value. A ledger override requires a complete approved resolution with
`scan_reader_1`, `scan_reader_2`, and `official_record_owner` pairwise distinct
after normalization and confirmed out of band. Inference and guessing are
forbidden. A group is eligible only with an explicit STT and either valid
workbook truth or approved ledger truth; unresolved cases remain excluded.

The ledger is authoritative only for OCR dataset/evaluation truth. It never
mutates or replaces the official business record. Each resolution records the
reason category (`blank`, `invalid`, or `conflict`), workbook snapshot digest,
ledger version, approval state/time, and opaque case/STT reference; raw values
remain private. The ledger digest is SHA-256 of the canonical ledger payload
excluding any digest field and is stored once in the companion manifest/seal,
never inside each resolution row.

The dataset seal binds the source-inventory digest, workbook digest, ledger
version/digest, and precedence algorithm. The source-inventory digest covers
source byte hashes, explicit STT mappings, layout dispositions, and dedupe/group
membership. Any source bytes, mapping, layout, grouping, workbook, ledger, or
resolution change invalidates candidates, sample, seal, reviews, and metrics and
requires regeneration and reapproval.

Operational intake requires at least 220 eligible real person groups after
source-hash dedupe, person/STT grouping, reviewed layout exclusions, and
ground-truth reconciliation, plus encryption and path gates. Collection
continues until at least 220 groups remain after every filter. If the pool is
below 220, processing stops before seal; the threshold is not reduced to 200. From that buffered pool, sealing
deterministically selects exactly 200. Only fully reconciled conflict groups may
be pinned train-only. The final group counts remain exactly 120 train, 30 dev,
and 50 sealed holdout. The 20-or-more surplus groups are acquisition/eligibility
buffer only and enter neither partitions nor metrics.

### Reconciliation Gate For The 16 Conflicts

- Before the approved dataset-truth precedence is applied, neither scan nor
  workbook receives guessed or inferred precedence.
- Two people independently read each scan as `scan_reader_1` and
  `scan_reader_2`.
- The person responsible for the personnel record acts as
  `official_record_owner` and confirms the conclusion against the authoritative
  official record.
- After identity normalization, all three roles are pairwise distinct. The two
  scan readers may later serve as primary/secondary dataset reviewers for the
  same case; the official-record owner may serve as neither.
- The outcome is recorded only in a local, private, git-ignored ledger; the
  official workbook remains read-only and unchanged.
- Incomplete confirmation excludes the group from the eligible cohort and all
  train/dev/holdout partitions.
- Unresolved disagreement fails closed; no guessing or silent source preference
  is permitted.

Train, dev, and holdout use separate review workbooks. A current-corpus preview
is a separate non-evaluable artifact and cannot satisfy a seal, metric, or
completion gate. All protected workbook values use strict text types; formulas
are neither emitted nor accepted. Generated outputs stay within the approved
ignored root and are written atomically with private permissions.

Human verification is independent of artifact generation. Every confirmed
label requires primary review. Secondary review covers all three target labels
(`citizen_id`, `birth_date`, and `full_name`) for all 50 holdout cases and for
exactly 24 of 120 train cases plus 6 of 30 dev cases. Train/dev sampling uses
only non-conflict cases that are not already double-reviewed; excluded cases
cannot replace or reduce the exact 24/6 requirement. Before labels or
predictions are opened, the sample is selected deterministically from sealed
case ids and partition. Its versioned algorithm, seed digest, membership, and
sample digest are persisted, and identical inputs must reproduce the same
sample. Conflict cases may use their two scan readers as primary/secondary
reviewers, but never the official-record owner. Reviewer names stored in XLSX
are self-declared audit metadata rather than authenticated identities, so all
distinct-human and role facts require out-of-band coordinator confirmation.
Missing, extra, or moved sample rows, sample tampering, normalized
primary/secondary equality, or missing/overlapping reconciliation roles fail
closed. Invalid confirmed labels fail. US-075 cannot complete until at least
200 real CCCD labels are nonblank, valid, and human verified and the required
50/24/6 cases have complete two-layer review.

### Holdout Custody And One-Shot Evaluation

The data coordinator is the sole holdout custodian and ACL owner. Holdout
inputs/crops, row-level truth, predictions, review workbooks, and evaluation
outputs remain in a separate BitLocker/LUKS workspace area. Access is
limited to the custodian plus a time-bounded designated secondary reviewer for
review; export or copying is forbidden. The data coordinator is the primary
holdout reviewer for `citizen_id`, `birth_date`, and `full_name`; the designated
reviewer is the distinct secondary reviewer for all three labels.

The technical/model owner and tuning operator cannot access row-level holdout
inputs, truth, predictions, mismatches, or error categories before or after
evaluation. They submit a frozen manifest binding the per-OS bundle digests.
Exactly one atomic blinded evaluation event consists of one execution on Ubuntu
24.04 and one execution on Windows 11 against identical sealed inputs, a parity
comparison, then one aggregate metric computation and pass/fail decision.

No retry, rerun, partial re-evaluation, per-OS tuning feedback, or third
execution is allowed. Any bundle/digest change invalidates the old evaluation;
it cannot be reused. Any completed event with a metric-gate failure, any
interrupted event, or any unauthorized access, ACL breach, copy, per-row
disclosure, repeated evaluation, diagnostic feedback, or other compromise
retires all 50 holdout cases immediately. The retired cases never enter train or
`active_train`, and no row-level diagnostics or error analysis is performed or
released from them in this goal/release cycle. A replacement cycle may begin
only after explicit user approval and requires 50 fresh real cases group-
disjoint from every current or historical train, dev, `active_train`, and
holdout group. Evidence records aggregate access/evaluation facts only, with no
identities or private paths. This is an overall model/release gate and dataset-
access contract; it is not currently implemented or proven.

Evaluation reconciles the expected sealed case ledger exactly. Duplicate or
unexpected prediction rows fail. Missing and invalid predictions remain in the
denominator as exact-match failures and contribute to CER. Aggregate output may
contain counts and digests, but no raw values, reviewer identities, filenames,
or private paths.

### Downstream Canonical Exact-Match Contract

Use one versioned field canonicalizer, with the same version and rules applied
independently to confirmed labels and predictions before any exact-match metric.
`citizen_id` is valid only as exactly 12 ASCII digits; leading zeroes are
preserved, and spaces, separators, or automatic correction are forbidden.
`birth_date` is valid only as a real Gregorian calendar date serialized exactly
as `dd/MM/yyyy`, including leading zeroes.

For `full_name`, normalize Unicode to NFC, trim leading/trailing whitespace,
collapse every internal whitespace run to one ASCII space, then uppercase while
preserving Vietnamese diacritics, hyphens, and token order. Accent stripping,
fuzzy matching, and spelling correction are forbidden. Exact match compares the
two canonical outputs. An invalid confirmed label fails evaluation; an invalid
prediction remains an exact-match mismatch. Freeze the canonicalizer version
with the metric definitions. Executable proof remains pending. This downstream
model-evaluation contract does not determine US-075 completion.

For the review-only pilot, the aggregate holdout decision passes only on
exactly 50 holdout cases when `citizen_id` exact match is at least `49/50`,
`birth_date` exact match is at least `48/50`, and canonical-normalized
`full_name` exact match is at least `45/50`; processing and path failures are
zero; and expected and observed rows reconcile exactly with no missing row.
Missing or invalid field predictions remain mismatches under the existing
contract and are never dropped. Aggregate CER is reported, but it is not an
additional or duplicate pass gate. A pass authorizes review-only pilot use
only: it never writes personnel automatically, and human review remains
mandatory. This downstream gate does not determine US-075 completion.

The same blinded aggregate event also applies the holdout utility gate. For
each target field, precision among outputs marked `Rõ` must be 100% under the
existing exact-match rule, including canonical normalization for `full_name`.
One false `Rõ` in any target field fails the gate and retires all 50 holdout
cases under the one-shot contract. On exactly 50 cases, `Rõ` coverage must be
at least `40/50` for `citizen_id`, `40/50` for `birth_date`, and `35/50` for
canonical-normalized `full_name`. A correct output marked `Cần kiểm tra` does
not count toward `Rõ` coverage. Only aggregate per-field `Rõ` counts,
precision, coverage, and pass/fail may leave the holdout area. This downstream
utility gate does not determine US-075 completion.

### Retention And Verified Purge

The data coordinator owns retention and purge. A 90-day clock starts from the
recorded `superseded_at` timestamp for each dataset seal or model version. The
scope is project-controlled OCR working copies/artifacts and superseded bundles:
rendered pages and temporary crops, candidates, mappings copied into the
workspace, reconciliation/review XLSX, labels, predictions, seal/private
manifests, and obsolete addon/model bundles when applicable. Authoritative
source scans in the record system and the official workbook are never deleted.

Only aggregate non-PII tombstone evidence remains: supersession and purge
timestamps, artifact-category counts, pre-purge aggregate digest(s), and
verifier approval. It contains no values, reviewer identities, filenames, or
private paths. A second distinct human verifies that post-purge inventory finds
zero in-scope artifacts and no temporary or backup residue.

On BitLocker/LUKS SSDs, verified purge means logical deletion plus absence and
readback-inventory proof; it does not claim physical overwrite or secure erase.
The current bundle plus at most one prior bundle may exist only within the
90-day window; the prior expires at 90 days. Failure or partial purge fails
closed and blocks release and the next data reuse. Model/app bundle purge is a
downstream pilot gate rather than a US-075 dataset-foundation completion gate.

### Downstream Fine-Tune Trigger

This is a downstream model-selection gate, not a US-075 completion gate. Before
any fine-tuning, freeze the baseline model, runtime, configuration,
deterministic preprocessing, and their digests, then run that exact candidate on
all 30 dev cases. Holdout may open for exactly one deterministic frozen
candidate only after its complete dev run achieves `citizen_id` exact match
`30/30`, `birth_date` exact match at least `29/30`, canonical-normalized
`full_name` exact match at least `27/30`, zero missing or invalid predictions,
and zero processing failures.

Before holdout access, deduplicate candidates with identical SHA-256 manifest
digests, then rank every distinct candidate that passes all dev gates by one
fixed lexicographic order: higher `citizen_id` exact match, then higher
`birth_date` exact match, then higher canonical-normalized `full_name` exact
match, then lower aggregate CER, then smaller total uncompressed logical
manifest bytes, then smaller signed archive bytes, then lower CPU p95, then the
lexicographically smaller SHA-256 manifest digest. Both size values must first
satisfy their independent `1,500,000,000`-byte gates. Freeze the one
selected candidate, its manifest digest, and its bound manifest before holdout.
Holdout results only evaluate the selected candidate and never select, rank,
tune, or replace a model. This selector uses no weighted score; its metric
definitions, any upstream weights, complete key order, and manifest digests are
frozen before holdout and cannot change after holdout results. If the baseline
is selected, skip fine-tuning.

If the baseline fails, inspect dev mismatches and classify them before training.
An invalid crop, layout, or deterministic-preprocessing result must be fixed in
versioned deterministic preprocessing and the frozen baseline rerun from
scratch; training may not hide or compensate for that defect. Fine-tuning is
allowed only for remaining recognition errors on valid crops. A preprocessing
change invalidates prior dev predictions/metrics and binds a new configuration
digest. Any model, runtime, configuration, or preprocessing change invalidates
the dev-to-holdout authorization and returns the changed candidate to the full
dev gate; no other candidate may use the authorization. This trigger never
permits holdout access or reuse.

### Downstream Field Review-Status Gate

Every OCR field defaults to `Cần kiểm tra`. A field may be marked `Rõ` only
when its layout is supported, its crop is valid, its field format is valid, and
its confidence meets that field's threshold. Calibrate each field-specific
threshold only on dev by maximizing `Rõ` coverage subject to 100% precision for
the predictions marked `Rõ`; if multiple thresholds produce the same maximum
coverage, choose the higher threshold. Before holdout access, the selected
thresholds must produce dev `Rõ` coverage of at least `24/30` `citizen_id`,
`24/30` `birth_date`, and `21/30` canonical-normalized `full_name`. Freeze the
thresholds with the selected model, runtime, configuration, and preprocessing
before holdout access.

An unsupported layout, invalid crop, invalid field format, confidence below the
frozen threshold, or model abstention remains `Cần kiểm tra`. No manual override
may promote a field to `Rõ`. This is a downstream model/UI gate, not a US-075
completion gate.

The app review surface always displays `citizen_id`, `birth_date`, and
`full_name`, regardless of status. Before a row commit, the user explicitly
confirms each field still marked `Cần kiểm tra` separately. All fields still
marked `Rõ` may be accepted together by one row-level confirmation. Any user
edit clears that field's OCR status and confidence, sets its provenance to
`user-edited`, and requires explicit reconfirmation before commit. OCR output is
never written automatically to personnel. This app-review enforcement is the
same downstream UI gate and does not determine US-075 completion.

### Downstream Supported-Layout Fingerprint Gate

Approved supported-layout fingerprints form a versioned frozen allowlist. An
input matches an allowed fingerprint only when it is A4 portrait within 3%
aspect-ratio tolerance,
auto-rotation is limited to multiples of 90 degrees, residual skew after
deskew is at most 3 degrees, and every required landmark's horizontal and
vertical offsets from the fingerprint position are at most 3% of page width and
height, respectively.

A3, stitched, missing-landmark, and unknown layouts are rejected and require a
rescan. There is no force override. A new layout requires its own separately
validated and released fingerprint before admission to the allowlist. This is a
downstream pipeline gate, not a US-075 completion gate.

### Optional Active-Learning Round

Only after the fine-tuning path is triggered and its initial dev evaluation,
one release cycle may run exactly
one optional active-learning round. One example is one verified crop of either
`citizen_id` or `birth_date`; `active_train` contains exactly 50 crop examples.
Sources are new or surplus real person groups group-disjoint from every sealed
200 group and all prior train/dev/holdout partitions. Multiple fields may come
from one active group, but the total remains 50 crops and no active group may
overlap any sealed group.

An auxiliary `active_train` membership manifest records explicit source hash,
STT, group id, field, crop digest, label-review metadata, selection algorithm/
version/seed, and `active_train` digest. Every crop requires primary review.
One independent secondary reviewer, distinct from the primary after normalized
identity checks, reviews all exactly 50 crops and their field/label assignments.
Missing review, equal normalized reviewer identity, or review failure blocks
execution and fails closed.

Active data may train only. It never enters dev, holdout, baseline comparison,
or release metrics and does not alter the 220-to-200 selection or sealed
120/30/50 assignments. No current, old, or retired holdout input, truth, or
prediction may enter `active_train`. Overlap, a count other than 50, invalid
label, manifest/digest tamper, or missing required review fails closed. A second
round requires a new user-approved release cycle. Model-training implementation
is downstream/pending and is not a US-075 completion gate.

### Downstream Signed Package Lifecycle

Each importable OCR package has one canonical all-file manifest that enumerates
exactly every logical file with its normalized relative path, byte length,
SHA-256 digest, role, and package compatibility declaration. A detached
RSA-PSS/SHA-256 signature covers the canonical manifest bytes. The app pins the
trusted public key and `key_id`; the private signing key remains offline.
Validation fails closed for an unsigned manifest, unknown `key_id`, invalid
signature, duplicate or unsafe path, extra or missing file, or byte-length or
digest mismatch.

The app imports packages only from an offline signed archive. It stages the
candidate separately, verifies signature, complete contents, compatibility, and
size, runs the packaged self-test, then atomically switches only after every
check passes. Keep at most the current package and one signed compatible prior,
also subject to the existing retention window. Rollback is an audited technical-
owner action only to that prior package; it may not bypass or revive invalid
release approvals.

Two independent hard limits apply: the signed archive itself must be at most
`1,500,000,000` bytes, and the sum of all uncompressed logical files enumerated
by the manifest must also be at most `1,500,000,000` bytes. The latter includes
the model, runtime, configuration, layout data, licenses, and metadata. The
package is fully offline-ready: no hidden first-run model download, installation,
or cache warmup/population is permitted, and every required runtime byte must be
present as a manifest-listed file. This lifecycle is a
downstream package/release gate, not a US-075 completion gate.

### Downstream Hardware Gates

`LOQ` is the proper name/model of the current Lenovo LOQ 15IRX9 working
machine. It is not a hardware class or minimum customer specification.

Pilot release requires CPU-only parity on this current LOQ: Ubuntu 24.04 and
Windows 11 must produce identical predictions from the same sealed/canonical
benchmark inputs. Canonical model, configuration, supported-layout fingerprint,
and canonicalizer identities must match. The OS-specific `win-x64` and
`linux-x64` runtime/RID bundles each have their own signed digest, and both
digests are bound into one release manifest; their runtime binary digests are
not required to be identical. Each OS must achieve p95 at or below 5 seconds per
page, peak RAM at or below exactly `4,000,000,000` bytes, and zero processing or
path failures.

Each OS benchmark starts one fresh CPU-only process and processes the same
canonical ordered 50 cases with no warmup run or discarded warmup case. For
each case, a monotonic E2E timer starts before input read/render and ends only
after normalized values, confidence, status, and the complete structured result
are produced. The first case therefore includes the first model load. Human UI
and review time are excluded. Sort all 50 case durations ascending; p95 is the
nearest-rank item 48. A failed, missing, or incompletely timed case remains a
failure and fails the zero-failure gate; it is never dropped, replaced, or
retried for the percentile.

Memory telemetry runs for the whole fresh-process benchmark at intervals no
greater than 100 ms. At each sample, sum resident-set bytes on Ubuntu or
working-set bytes on Windows for the main process and every descendant process;
the maximum summed sample is peak RAM. External OS page cache outside those
process resident/working sets is excluded. A process crash, missing descendant,
or incomplete telemetry fails the run.

Parity compares canonical Ubuntu and Windows result bytes byte-for-byte. The
canonical payload fixes case order, field order, normalized values, status,
confidence as an integer in `0..10000`, layout, abstention, error codes, and
aggregate metrics. Timing, RAM, and hardware/OS/power-mode fingerprints remain
separate evidence and are not part of the canonical result bytes. Aggregate
evidence contains no PII.

Every actual customer machine has a separate pre-deployment acceptance gate on
its real OS and hardware. It must pass a fully offline E2E run with p95 at or
below 5 seconds per page, peak RAM at or below exactly `4,000,000,000` bytes,
and zero processing or path failures under the same fresh-process timing and
memory protocol. A LOQ pass cannot substitute for a customer-machine pass, and a
customer-machine pass does not redefine LOQ parity. The addon must satisfy both
independent `1,500,000,000`-byte package limits above. These downstream gates do
not weaken any dataset, privacy, encryption, path, review, or metric gate.

The pilot ships CPU-only `win-x64` and `linux-x64` RID bundles. ARM64 is not a
speculative pilot target. Add an ARM64 RID bundle only when an actual customer
needs it, then run the full validation and that customer's separate acceptance
on the ARM64 bundle before deployment.

### Downstream License and Offline Redistribution Gate

Every redistributed dependency uses an approved license from this allowlist:
MIT, BSD-2-Clause, BSD-3-Clause, Apache-2.0, ISC, Python-2.0, or CC0. A model may
instead use a verified commercial license that explicitly permits offline
redistribution. Unknown, research-only, noncommercial, GPL, AGPL, SSPL, and any
license with unapproved obligations are blocked.

Each release has a signed manifest binding the complete SBOM, license texts,
required notices, and shipped bundle digests. The installed product is complete
and performs no runtime downloads of models, dependencies, or license material.
This is a downstream release gate, not a US-075 completion gate.

### Downstream Release Authorization

Pilot release requires three pairwise-distinct humans after normalized identity
checks and out-of-band confirmation: the data coordinator approves the dataset,
review, reconciliation, and retention/purge gates; the technical owner approves
model metrics, security, offline operation, addon integrity, LOQ cross-OS
parity, and every customer-machine gate; and the final user/product owner
approves automated UI results and UAT.

The reusable release manifest binds the dataset seal, model, runtime,
configuration, addon, app build, supported-layout fingerprints, each RID bundle
with its signed digest, and signed SBOM/license evidence. A separate
per-customer deployment manifest references the
release digest and binds that customer's machine evidence, acceptance, and
approval. A new customer requires separate deployment acceptance and approval,
but does not change the release when its bound digests and configuration are
unchanged. Any change to a bound dataset seal, model, runtime, configuration,
addon, app build, supported-layout fingerprint, RID-bundle identity/digest, or
SBOM/license evidence invalidates the relevant approval and creates a new
release. A missing, expired, revoked, rejected, role-colliding, or unbound
approval blocks its release or deployment. Approval evidence contains only
role, status, timestamp, and manifest digest; it contains no PII or private
paths. These are downstream gates, not US-075 completion gates.

For each customer-machine deployment, the technical owner approves installation,
bundle digest, fully offline E2E, p95, RAM, path, and security evidence. The
final user/product owner approves UAT on that exact machine. When the release
and dataset digests are unchanged, the deployment inherits data-coordinator
approval through the bound release and dataset digests. Any change to the
release-bound set above creates a new release and requires fresh approvals from
all three release roles. This deployment approval
gate is downstream and does not determine US-075 completion.

## Alternatives Considered

1. Split by source hash only. Rejected because different-byte scans can still
   belong to one person and leak across partitions.
2. Infer identity or truth from filename text, file ordinal, OCR output, fuzzy
   matching, or name matching. Rejected because only the reviewed STT join to a
   matching authoritative official-workbook row is sufficiently explicit and
   auditable.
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
10. Add custom file encryption or password-protected XLSX. Rejected because OS
    volume encryption is the storage boundary and review workbooks must remain
    directly openable in LibreOffice.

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
- If all 16 conflicts reconcile, their train-only pins reduce newly selected
  train capacity to 104 groups; unresolved groups provide no capacity claim.
- Separate workbooks and the exact 50/24/6 two-layer review add manual
  operational work.
- Any mapping, grouping, label, or seal correction requires regeneration and
  re-verification instead of an in-place shortcut.

## Verification Rules

- Prove the official-workbook SHA-256 is unchanged before/after success and
  failure paths.
- Prove the official-record owner/coordinator supplies additional same-layout
  real QNDB scans; every group has an explicit reviewed STT mapping and matching
  authoritative official-workbook row; inferred, missing, ambiguous, or
  unmatched joins are rejected; and only aggregate acquisition counts are
  recorded.
- Prove dataset truth uses approved ledger truth only for blank, invalid, or
  conflicting workbook CCCD and otherwise uses valid matching workbook truth;
  ledger overrides have complete approved, pairwise-distinct, out-of-band-
  confirmed roles; unresolved cases stay excluded; and the ledger never changes
  the official business record.
- Prove resolution metadata and seal binding include the required workbook,
  ledger, approval, reason, opaque-reference, source-inventory, and precedence
  evidence without raw values. Prove the ledger digest is SHA-256 of canonical
  payload excluding any digest field and is stored once in the companion
  manifest/seal. Any source bytes/mapping/layout/grouping or
  workbook/ledger/resolution change must invalidate candidates, sample, seal,
  reviews, and metrics and require regeneration/reapproval.
- Prove at least 220 eligible real groups remain after hash dedupe, person/STT
  grouping, layout rejection, reconciliation, encryption, and path gates;
  prove exact deterministic selection of 200, exact 120/30/50 assignments, and
  only reconciled pins train-only.
- Prove byte-hash dedupe and STT/person grouping prevent every cross-partition
  duplicate, including different-byte rescans.
- Prove exact case-row reconciliation across seal, partition workbooks, reviews,
  predictions, and metrics.
- Prove every label has primary review; all three target labels have distinct
  secondary review for all 50 holdout cases, exactly 24 non-conflict train
  cases, and exactly 6 non-conflict dev cases; conflict or already
  double-reviewed cases never enter or replace the train/dev sample;
  conflict-role identities are pairwise distinct; official-record owners never
  review their conflict cases; and all role facts have out-of-band coordinator
  confirmation.
- Prove the train/dev sample is selected from sealed case ids and partition
  before labels or predictions are opened, persists its algorithm version and
  seed digest, ordered membership, and sample digest, reproduces from identical
  inputs, and rejects missing, extra, or moved rows, sample digest mismatch or
  tampering, and normalized primary/secondary equality.
- Prove the data coordinator is sole holdout custodian/ACL owner; row-level
  holdout artifacts stay in a separate encrypted area with only time-bounded
  secondary-review access and no copy/export; coordinator is primary reviewer
  and the designated distinct human is secondary for all three labels;
  technical/tuning roles have no row-level or diagnostic access; and one atomic
  event executes the frozen manifest-bound bundle once on Ubuntu 24.04 and once
  on Windows 11, compares parity, and computes aggregate metrics/pass-fail once.
  Prove no retry/rerun/partial evaluation/feedback/third execution; any metric-
  gate failure, interruption, change, or compromise retires all 50 cases; retired
  cases never enter train/`active_train` or row-level diagnostics in this goal/
  release cycle; and only explicit user approval may start a replacement cycle
  with 50 fresh real cases disjoint from every current or historical train, dev,
  `active_train`, and holdout group. Record aggregate evidence only.
- For the downstream optional active-learning round, prove exactly 50 verified
  `citizen_id`/`birth_date` crops from new/surplus real groups disjoint from all
  sealed and prior partition/holdout groups; exact `active_train` manifest and
  digest metadata; primary review on every crop; one distinct independent
  secondary reviewer for all 50 crops and field/label assignments; train-only
  use; no holdout-derived data; unchanged
  220-to-200 and 120/30/50 seals; fail-closed overlap/count/label/review/tamper;
  and no second round without a new user-approved release cycle.
- For downstream model selection, prove exactly one deterministic candidate is
  frozen by model/runtime/configuration/preprocessing digests and completes all
  30 dev cases before holdout authorization; prove exact `30/30` `citizen_id`,
  at least `29/30` `birth_date`, at least `27/30` canonical-normalized
  `full_name`, zero missing/invalid predictions, and zero processing failures. A
  passing baseline skips training. Prove all candidates passing every dev gate
  are deduplicated by identical SHA-256 manifest digest, then ranked before
  holdout by higher `citizen_id`, higher `birth_date`, higher canonical-normalized
  `full_name` exact match, lower aggregate CER, smaller total uncompressed
  logical manifest bytes, smaller signed archive bytes, lower CPU p95, then the
  lexicographically smaller SHA-256 manifest digest. Prove both size values meet
  their independent `1,500,000,000`-byte gates; one candidate,
  manifest digest, and manifest are frozen; holdout results never select or
  replace a model; and metric definitions, upstream weights, ordering, and
  manifest digests do not change after holdout results. A failing baseline receives dev-mismatch
  classification; crop/layout/preprocessing defects are fixed deterministically
  and force a fresh full dev run; any bound-component change invalidates
  authorization; and only recognition errors on valid crops may enter
  fine-tuning.
- Prove missing/invalid predictions are exact mismatches and contribute to CER.
- Prove each field's dev-only status threshold maximizes `Rõ` coverage subject
  to 100% precision; equal-coverage thresholds choose the higher threshold;
  pre-holdout dev `Rõ` coverage is at least `24/30` `citizen_id`, `24/30`
  `birth_date`, and `21/30` canonical-normalized `full_name`; and the selected
  thresholds are frozen before holdout. This is not a US-075 completion gate.
- Prove canonical exact match uses the same frozen versioned canonicalizer for
  labels and predictions: exactly 12 ASCII digits for `citizen_id`; valid
  Gregorian `dd/MM/yyyy` for `birth_date`; and NFC, trim, single-space collapse,
  and uppercase for `full_name` while preserving Vietnamese diacritics, hyphens,
  and token order. Prove no spaces/separators/auto-correction for `citizen_id`,
  no accent stripping/fuzzy/spelling correction for names, invalid labels fail,
  and invalid predictions remain mismatches. This is not a US-075 completion
  gate.
- For the downstream review-only pilot, prove the holdout decision covers
  exactly 50 cases; requires at least `49/50` `citizen_id`, `48/50`
  `birth_date`, and `45/50` canonical-normalized `full_name` exact matches;
  requires zero processing/path failures and exact row reconciliation with no
  missing row; keeps missing/invalid field predictions as mismatches; reports
  aggregate CER without treating it as another pass gate; and permits no
  automatic personnel write because human review remains mandatory. This is
  not a US-075 completion gate.
- Prove the downstream app always displays `citizen_id`, `birth_date`, and
  `full_name`; requires separate explicit confirmation of every `Cần kiểm tra`
  field before row commit; permits the remaining `Rõ` fields to be accepted by
  one row-level confirmation; clears a field's OCR status/confidence, records
  `user-edited` provenance, and requires reconfirmation after any user edit; and
  never writes OCR output automatically to personnel. This is not a US-075
  completion gate.
- Prove approved supported-layout fingerprints form a versioned frozen
  allowlist; a match is A4 portrait within 3% aspect-ratio tolerance, rotates
  automatically only by multiples of 90 degrees, has residual skew after
  deskew at most 3 degrees, and keeps every required landmark's horizontal and
  vertical offsets at most 3% of page width and height. Prove A3, stitched,
  missing-landmark, and unknown layouts are rejected for rescan, no force
  override exists, and a new layout requires a separately validated and
  released fingerprint. This is not a US-075 completion gate.
- In the same blinded aggregate event, prove every target field has 100%
  precision among outputs marked `Rõ`; one false `Rõ` fails the gate and retires
  all 50 cases. Prove `Rõ` coverage on exactly 50 cases is at least `40/50`
  `citizen_id`, `40/50` `birth_date`, and `35/50` canonical-normalized
  `full_name`; correct outputs marked `Cần kiểm tra` do not count toward that
  coverage. Only aggregate per-field counts, precision, coverage, and pass/fail
  leave the holdout area. This is not a US-075 completion gate.
- Prove strict text/formula safety, private atomic writes, ignored-root
  containment, deterministic reruns, and LibreOffice openability.
- Prove every project-controlled mutable workspace destination is protected by
  BitLocker on Windows or LUKS on Ubuntu/Linux before any write and that no
  unencrypted temp/copy is created. Prove originals outside the workspace stay
  read-only without requiring relocation or source-volume-encryption evidence,
  with approved path, least privilege, containment, applicable signature/type
  validation, before/after workbook and source-inventory SHA-256, and no-write
  evidence.
- Prove captured stdout/stderr and tracked diffs contain no raw PII or private
  paths, and every generated artifact is ignored by git.
- Reject evaluation of the current-corpus preview.
- Prove the data-coordinator-owned 90-day purge starts at recorded
  `superseded_at`, preserves authoritative record-system scans and the official
  workbook, retains only aggregate non-PII tombstones, and receives distinct
  second-human verification of zero scoped artifacts and zero temp/backup
  residue. Prove current-plus-one-prior is limited to the window, prior expiry
  is enforced, SSD evidence makes no overwrite/secure-erase claim, and any
  failed/partial purge blocks release and next data reuse.
- For the downstream package lifecycle, prove the canonical all-file manifest,
  detached RSA-PSS/SHA-256 signature, pinned public key/`key_id`, and offline
  private key; fail closed on unsigned/unknown/extra/missing/digest/length/path
  violations; accept only offline signed import; verify compatibility and both
  size limits in staging, run the packaged self-test, and atomically switch;
  retain only current plus one signed compatible prior; permit only audited
  technical-owner rollback to that prior without bypassing approvals; enforce
  both independent `1,500,000,000`-byte limits; and reject hidden first-run
  model download, installation, or cache warmup/population. This is not a US-075
  completion gate.
- For downstream pilot release, prove LOQ CPU-only Ubuntu 24.04/Windows 11
  prediction parity and per-OS performance from identical sealed/canonical
  inputs with matching canonical model, configuration, supported-layout, and
  canonicalizer identities. Prove the OS-specific `win-x64` and `linux-x64`
  runtime/RID bundles each have their own signed digest, both digests are bound
  into one release manifest, and runtime binary digests need not be identical.
  Prove each OS uses one fresh CPU-only
  process for the ordered 50 cases with no warmup discard; monotonic E2E timing
  spans input read/render through the complete structured result and includes
  first model load; p95 is nearest-rank item 48; failed cases remain failures.
  Prove peak main-plus-descendant resident/working-set memory is at most exactly
  `4,000,000,000` bytes using whole-run samples no more than 100 ms apart,
  excluding external page cache, with crash/incomplete telemetry failing.
  Prove canonical result bytes match byte-for-byte for case/field order,
  normalized values, status, integer `0..10000` confidence, layout, abstention,
  error codes, and aggregate metrics, while timing/RAM/OS fingerprints remain
  separate. Separately prove every actual customer machine passes offline E2E
  under the same performance/failure protocol; prove neither pass substitutes
  for or redefines the other and the addon satisfies both independent
  `1,500,000,000`-byte package limits. This is not a US-075 completion gate.
- Prove the pilot ships CPU-only `win-x64` and `linux-x64` RID bundles; ARM64 is
  added only for an actual customer need and then receives a separate RID
  bundle, full validation, and customer acceptance.
- Prove every redistributed dependency uses MIT, BSD-2-Clause, BSD-3-Clause,
  Apache-2.0, ISC, Python-2.0, or CC0, or a model uses a verified commercial
  license permitting offline redistribution. Block unknown, research-only,
  noncommercial, GPL, AGPL, SSPL, and unapproved obligations. Prove the signed
  release manifest binds the complete SBOM, license texts, required notices,
  and bundle digests, and that runtime downloads never occur.
- Prove three normalized, out-of-band-confirmed, pairwise-distinct downstream
  approvals cover the data-coordinator, technical-owner, and final
  user/product-owner responsibilities. Prove the reusable release manifest is
  separate from each per-customer deployment manifest; a new customer receives
  separate acceptance and approval without changing the release when bound
  digests and configuration remain unchanged; and any change to the bound
  dataset seal, model, runtime, configuration, addon, app build, supported-
  layout fingerprint, RID-bundle identity/digest, or SBOM/license evidence
  invalidates the relevant approval and creates a new release. Prove missing, expired,
  revoked, rejected, colliding, or unbound approval blocks its release or
  deployment, and evidence contains only role/status/timestamp/manifest digest.
- For each customer machine, prove the technical owner approves installation,
  bundle digest, fully offline E2E, p95, RAM, path, and security evidence, and
  the final user/product owner approves UAT on that exact machine. Prove an
  unchanged deployment inherits data-coordinator approval only through the
  bound release and dataset digests. Any change to that release-bound set
  creates a new release requiring fresh
  approvals from all three release roles. This is not a US-075 completion gate.

## Follow-Up

- Keep US-075 planned until implementation proof and the human-review completion
  gates are both satisfied.
- Reconcile all 16 conflicts through two independent scan reads and
  official-record-owner confirmation before considering them eligible.
- Record only aggregate, non-PII evidence in the story after verification.
- Keep executable ledger authority, canonical digest, source-inventory binding,
  invalidation, and synthetic self-test support pending; the current story
  verification does not prove these new contract requirements.
- Keep holdout custody, ACL enforcement, blinded one-shot evaluation, compromise
  retirement, and synthetic proof pending; current verification does not prove
  this gate.
- Keep active-learning model implementation and proof pending; current
  verification does not prove or authorize the round.
- Keep the downstream fine-tune trigger, deterministic pre-holdout candidate
  ranking, one-candidate freeze, no-holdout-selection, and mismatch-
  classification proof pending; none determines US-075 completion.
