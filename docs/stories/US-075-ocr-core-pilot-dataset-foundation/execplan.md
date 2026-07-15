# Exec Plan

## Goal

Build the smallest safe local dataset-review and sealed-evaluation foundation
for the three-field OCR pilot.

## Scope

In scope:

- Keep the project-controlled mutable OCR workspace local, private, git-ignored,
  and on a BitLocker-protected Windows or LUKS-protected Ubuntu/Linux volume.
  This includes every copied scan/page/crop/temp, mutable map/label/prediction,
  reconciliation ledger/review XLSX, candidate ledger, seal/manifest, training
  dataset/checkpoint, and output/bundle written there.
- Before any write, fail closed unless the destination workspace has
  OS-volume-encryption evidence; never create an unencrypted temp/copy.
- Allow original authoritative record-system scans and the official workbook to
  remain in existing controlled read-only storage outside the encrypted
  workspace without relocation or source-volume-encryption evidence. Require
  approved paths, least-privilege read-only access, containment, applicable
  signature/type validation, before/after workbook and source-inventory SHA-256,
  and no-write proof.
- Hash the official workbook before and after every candidate/preview operation
  and treat it as read-only.
- Join sources to official rows only through an explicit reviewed STT map;
  record unsupported layouts as reviewed exclusions rather than silently
  dropping them.
- Acquire additional real QNDB scans in the same supported layout from the
  official-record owner/coordinator. Require every person group to have an
  explicit reviewed STT mapping and matching authoritative official-workbook
  row; filename text, file ordinal, OCR output, fuzzy matching, and name
  matching may not infer STT or truth. Record aggregate acquisition counts only.
- Apply dataset-truth precedence per explicit STT: approved reconciliation-
  ledger truth when workbook CCCD is blank, invalid, or conflicts; otherwise
  valid matching workbook truth. Ledger overrides require complete approved,
  pairwise-distinct normalized roles confirmed out of band; unresolved cases
  remain ineligible. The ledger governs OCR dataset/evaluation only and never
  changes the official business record.
- Deduplicate identical source bytes by SHA-256, then group every different-byte
  scan sharing one person/STT before selection or partitioning.
- Before applying approved dataset-truth precedence, reconcile the 16
  scan/workbook conflicts without guessing or inference: two people
  independently read each scan, then the person responsible for the record
  confirms against the authoritative official record.
- Require normalized `scan_reader_1`, `scan_reader_2`, and
  `official_record_owner` identities to be pairwise distinct. Scan readers may
  serve as primary/secondary reviewers for the case; the owner may not.
- Record outcomes only in a local/private/git-ignored ledger and never edit the
  official workbook. Incomplete or disputed groups remain outside eligibility
  and all partitions; unresolved disagreement fails closed.
- Require an operational pool of at least 220 eligible real person groups after
  hash dedupe, person/STT grouping, layout rejection, reconciliation,
  encryption, and path gates. Continue collection until 220 remain after every
  filter. Stop before seal below 220; do not lower the gate to 200. Deterministically select exactly 200, pin only
  fully reconciled conflict groups to train, and assign 120 train, 30 dev, and
  50 sealed holdout groups. Surplus groups remain outside partitions/metrics.
- Generate separate train, dev, and holdout review workbooks plus a visibly
  non-evaluable current-corpus preview workbook.
- Require primary human verification on every confirmed label and distinct
  secondary verification of `citizen_id`, `birth_date`, and `full_name` for all
  50 holdout cases, exactly 24 of 120 non-conflict train cases, and exactly 6 of
  30 non-conflict dev cases. Conflict and already double-reviewed cases are
  excluded from the train/dev pool and cannot replace the exact 24/6 sample.
- Select the train/dev sample deterministically from sealed case ids and
  partition before labels or predictions are opened. Persist the versioned
  algorithm, seed digest, membership, and sample digest so identical inputs
  reproduce the same sample.
- Reconcile the sealed case ledger, review rows, and prediction rows exactly;
  count missing or invalid predictions as mismatches and in CER.
- Make the data coordinator sole holdout custodian/ACL owner. Keep holdout
  inputs/crops, row-level truth, predictions, review XLSX, and evaluation
  outputs in a separate BitLocker/LUKS workspace area with only time-bounded
  designated-secondary-reviewer access and no export/copy. The coordinator is
  primary reviewer and the designated distinct human is secondary reviewer for
  all three target labels.
- Deny technical/model owners and tuning operators row-level holdout and
  diagnostic access. Accept a frozen manifest binding per-OS bundle digests. Run
  exactly one atomic blinded event: one Ubuntu 24.04 execution and one Windows
  11 execution against identical sealed inputs, parity comparison, then one
  aggregate metric computation/pass-fail. Release aggregate output only.
- Enforce strict text types, formula rejection, atomic/private output,
  ignored-root containment, OS-encrypted-volume preflight, deterministic reruns,
  LibreOffice openability, and aggregate-only stdout/stderr.
- Record `superseded_at` for superseded dataset seals and apply the
  data-coordinator-owned 90-day retention/purge policy to project-controlled OCR
  artifacts. Never delete authoritative record-system scans or the official
  workbook.

Out of scope:

- Model training, app integration, addon packaging, and Windows runtime proof
  for the product app/addon. Windows BitLocker storage proof for US-075 remains
  in scope. Their downstream pilot release/deployment acceptance contract is
  recorded here but is not a US-075 completion gate.
- Generating, guessing, or approving human labels.
- Editing the official workbook or copying real values into tracked evidence.
- Custom file encryption or password-protected XLSX; OS volume encryption is
  required so ordinary LibreOffice review remains available.
- Evaluating the current corpus before the exact cohort and review gates pass.
- Implementing product model/app bundle purge in US-075; that remains a
  downstream pilot gate, while this story records the shared policy.
- Implementing active-learning model training in US-075; the optional round and
  its proof remain downstream pending.

Downstream exact-match evaluation uses one frozen, versioned field canonicalizer
for both confirmed labels and predictions before metrics. Accept `citizen_id`
only as exactly 12 ASCII digits, preserving leading zeroes and rejecting spaces,
separators, or automatic correction. Accept `birth_date` only as a valid
Gregorian date serialized exactly as `dd/MM/yyyy` with leading zeroes.

Canonicalize `full_name` by Unicode NFC, leading/trailing trim, collapse of every
whitespace run to one ASCII space, and uppercase while preserving Vietnamese
diacritics, hyphens, and token order. Never strip accents or use fuzzy matching
or spelling correction. Compare only canonical outputs; fail evaluation for an
invalid label and retain an invalid prediction as a mismatch. Executable proof
is pending. This downstream model-evaluation contract does not determine US-075
completion.

Downstream model selection freezes model/runtime/configuration/preprocessing
digests and runs the exact candidate on all 30 dev cases before fine-tuning.
Holdout opens for exactly one deterministic frozen candidate only after
`citizen_id` exact `30/30`, `birth_date` exact at least `29/30`, canonical-
normalized `full_name` exact at least `27/30`, zero missing or invalid
predictions, and zero processing failures. Before holdout access, deduplicate
candidates with identical SHA-256 manifest digests, then rank every distinct
candidate passing all dev gates by higher `citizen_id` exact match, higher
`birth_date` exact match, higher canonical-normalized `full_name` exact match,
lower aggregate CER, smaller total uncompressed logical manifest bytes, smaller
signed archive bytes, lower CPU p95, then the lexicographically smaller SHA-256
manifest digest. Require both size values to meet their independent
`1,500,000,000`-byte gates. Freeze the one selected
candidate, manifest digest, and manifest; holdout results never select, rank,
tune, or replace a model. Freeze metric definitions, any upstream weights, the
complete ordering, and manifest digests before holdout; do not change them after
holdout results. A selected baseline skips training. A failure
requires dev-mismatch classification: fix crop/layout/deterministic-
preprocessing defects, version and digest the change, invalidate prior dev
results and holdout authorization, and rerun the full dev gate. Fine-tune only
recognition errors on valid crops; never use training to conceal preprocessing
defects or access/reuse holdout data. Any model/runtime/configuration/
preprocessing change returns the candidate to dev, and no other candidate
inherits authorization. This is not a US-075 completion gate.

Downstream field review status defaults every OCR field to `Cần kiểm tra`.
Mark `Rõ` only when the layout and crop are valid, the field format is valid,
and confidence meets a field-specific threshold. For each field, dev-only
calibration selects the threshold that maximizes `Rõ` coverage subject to 100%
precision; equal maximum coverage selects the higher threshold. Before holdout,
the selected thresholds must produce dev `Rõ` coverage of at least `24/30`
`citizen_id`, `24/30` `birth_date`, and `21/30` canonical-normalized `full_name`.
Freeze those thresholds with the selected model/runtime/configuration/
preprocessing before holdout. Unsupported layout, invalid crop or format, low
confidence, and abstention stay `Cần kiểm tra`; manual override cannot promote
them to `Rõ`. Implementation and UI enforcement remain downstream and do not
determine US-075 completion.

The downstream app always displays `citizen_id`, `birth_date`, and `full_name`.
Before row commit, require a separate explicit confirmation for every field
still marked `Cần kiểm tra`; allow all fields still marked `Rõ` to be accepted by
one row-level confirmation. Any user edit clears the edited field's OCR status
and confidence, sets provenance to `user-edited`, and requires reconfirmation.
Never write OCR output automatically to personnel. This UI enforcement remains
downstream and does not determine US-075 completion.

The downstream pipeline accepts only approved supported-layout fingerprints
from a versioned frozen allowlist. Require A4 portrait within 3% aspect-ratio
tolerance; allow automatic rotation only in multiples of 90 degrees; require
residual skew after deskew at most 3 degrees; and require every required
landmark's horizontal and vertical offsets from its fingerprint position at
most 3% of page width and height, respectively. Reject A3, stitched, missing-
landmark, and unknown layouts and require a rescan. Do not provide a force
override. Admit a new layout only through its own separately validated and
released fingerprint. This gate does not determine US-075 completion.

The downstream review-only pilot holdout decision uses exactly 50 cases and
passes only with at least `49/50` `citizen_id`, `48/50` `birth_date`, and
`45/50` canonical-normalized `full_name` exact matches, zero processing/path
failures, and exact row reconciliation with no missing row. Missing or invalid
field predictions remain mismatches and are never dropped. Aggregate CER is
reported but is not another pass gate. A pass never enables automatic personnel
writes; human review remains mandatory. This does not determine US-075
completion.

The same blinded aggregate event applies the downstream holdout utility gate.
For each target field, precision among outputs marked `Rõ` must be 100% under
the existing exact-match rule, including canonical normalization for
`full_name`; one false `Rõ` fails and retires all 50 holdout cases. On exactly
50 cases, `Rõ` coverage must be at least `40/50` `citizen_id`, `40/50`
`birth_date`, and `35/50` canonical-normalized `full_name`. Correct outputs
marked `Cần kiểm tra` do not count toward `Rõ` coverage. Only aggregate
per-field counts, precision, coverage, and pass/fail leave the holdout area.
This gate does not determine US-075 completion.

Downstream package lifecycle uses one canonical all-file manifest containing
every logical file's normalized relative path, byte length, SHA-256 digest,
role, and compatibility declaration. Sign its canonical bytes with a detached
RSA-PSS/SHA-256 signature; pin the trusted public key and `key_id` in the app,
and keep the private key offline. Fail closed on unsigned/invalid signatures,
unknown keys, duplicate or unsafe paths, extra/missing files, and length/digest
mismatches.

Accept only offline signed imports. Verify signature, contents, compatibility,
and both size limits in staging, run the packaged self-test, then atomically
switch. Retain only current plus one signed compatible prior within the
retention window. Permit rollback only as an audited technical-owner action to
that prior, without bypassing or reviving invalid approvals. Enforce independent
hard maxima of `1,500,000,000` bytes for the signed archive and
`1,500,000,000` bytes for the total uncompressed logical manifest files,
including model, runtime, configuration, layout data, licenses, and metadata.
Forbid hidden first-run model download, installation, or cache warmup/population;
require every runtime byte up front as a manifest-listed file. This is downstream
and does not determine US-075 completion.

Downstream pilot release defines `LOQ` as the current Lenovo LOQ 15IRX9 working
machine, not a hardware class or customer minimum. CPU-only Ubuntu 24.04 and
Windows 11 predictions on that LOQ must be identical from the same
sealed/canonical inputs. Canonical model, configuration, supported-layout
fingerprint, and canonicalizer identities must match. The OS-specific `win-x64`
and `linux-x64` runtime/RID bundles each have their own signed digest, and both
digests are bound into one release manifest; runtime binary digests need not be
identical. Each OS must meet p95 at or below 5 seconds/page, peak RAM at or below
exactly `4,000,000,000` bytes, and zero processing/path failures.

Run each OS benchmark in one fresh CPU-only process over the same canonical
ordered 50 cases, with no warmup or discarded case. Use a monotonic E2E timer
from before each input read/render until normalized values, confidence, status,
and the complete structured result exist; include first model load in the first
case and exclude human UI/review time. Sort the 50 durations and use nearest-
rank item 48 for p95. Failed, missing, or incompletely timed cases remain
failures and are not dropped, replaced, or retried.

Sample memory no more than 100 ms apart across the full run. Each sample sums
the main process and every descendant's resident-set bytes on Ubuntu or working-
set bytes on Windows; the maximum sum is peak RAM, excluding external OS page
cache. Crash, missing descendants, or incomplete telemetry fails. Compare
canonical Ubuntu/Windows result bytes byte-for-byte for case/field order,
normalized values, status, confidence integer `0..10000`, layout, abstention,
error codes, and aggregate metrics. Keep timing, RAM, and hardware/OS/power-mode
fingerprints as separate evidence.

Every actual customer machine separately must pass fully offline E2E under the
same fresh-process timing, exact-byte RAM, telemetry, and zero-failure protocol
on its real OS/hardware. LOQ proof cannot replace customer acceptance, customer
proof cannot redefine LOQ parity, and the addon must satisfy both independent
`1,500,000,000`-byte package limits. These performance/parity gates do not
determine US-075 completion.

Ship the CPU-only pilot as `win-x64` and `linux-x64` RID bundles. Add ARM64 only
for an actual customer need, as a separate RID bundle subject to the full
validation and that customer's acceptance. Permit redistribution only under
MIT, BSD-2-Clause, BSD-3-Clause, Apache-2.0, ISC, Python-2.0, or CC0, or for a
model under a verified commercial license allowing offline redistribution.
Block unknown, research-only, noncommercial, GPL, AGPL, SSPL, and licenses with
unapproved obligations. Bind the complete SBOM, license texts, required notices,
and bundle digests in a signed release manifest. Do not permit runtime downloads.

Downstream release also requires three pairwise-distinct humans after normalized
identity and out-of-band confirmation. The data coordinator approves dataset,
review, reconciliation, and retention/purge gates; the technical owner approves
model metrics, security, offline operation, addon integrity, LOQ parity, and
every customer-machine gate; the final user/product owner approves automated UI
results and UAT. Keep one reusable release manifest binding the dataset seal,
model, runtime, configuration, addon, app build, supported-layout fingerprints,
each RID bundle with its signed digest, and signed SBOM/license evidence. Create
a separate per-customer
deployment manifest referencing that release digest and binding the customer
machine's evidence, acceptance, and approval. A new customer requires separate
deployment acceptance and approval without a new release when bound digests and
configuration are unchanged. Any change to a bound dataset seal, model, runtime,
configuration, addon, app build, supported-layout fingerprint, RID-bundle
identity/digest, or SBOM/license evidence invalidates the relevant approval and
creates a new release. Missing, expired, revoked, rejected, colliding,
or unbound approval blocks its release or deployment. Store only role/status/
timestamp/manifest digest, never PII/private paths. These gates do not determine
US-075 completion.

For each customer-machine deployment, require the technical owner to approve
installation, bundle digest, fully offline E2E, p95, RAM, path, and security
evidence, and require the final user/product owner to approve UAT on that exact
machine. Let an unchanged deployment inherit data-coordinator approval only
through the bound release and dataset digests. Any change to that release-bound
set creates a new release and
requires fresh approvals from all three release roles. This remains downstream
and does not determine US-075 completion.

Only after the fine-tuning path is triggered and its initial dev evaluation,
one optional downstream active-learning
round may create exactly 50 verified `citizen_id` or `birth_date` crop examples
in an auxiliary `active_train` manifest. Sources are new/surplus real groups
disjoint from every sealed 200 group and all prior partitions/holdouts. Multiple
fields may share one active group, but total crops remain 50 and no active group
overlaps a sealed group. Record source hash, STT, group id, field, crop digest,
label-review metadata, selection algorithm/version/seed, and `active_train`
digest.

Every crop requires primary review. One independent secondary reviewer, distinct
from the primary after normalized identity checks, reviews all exactly 50 crops
and their field/label assignments. Missing review, equal normalized reviewer
identity, or review failure blocks execution and fails closed. Active data is train-only and never enters
dev, holdout, baseline comparison, or release metrics; it changes neither
220-to-200 nor 120/30/50. No current/old/retired holdout data may enter. Overlap,
count other than 50, invalid label, tamper, or missing review fails closed. A
second round requires a new user-approved release cycle.

## Risk Classification

Risk flags:

- Personnel identifiers and birth/name ground truth.
- Read access to the official workbook and customer scans.
- Different source bytes may still represent one person, so source-only
  splitting can leak identity across partitions.
- Holdout exposure, join shrinkage, or dropped prediction failures can inflate
  release metrics.

Hard gates:

- Every project-controlled mutable workspace destination is backed by BitLocker
  or LUKS before any write. Mutable/generated artifacts resolve inside the
  approved ignored root, remain ignored by git, and use no unencrypted temp/copy.
- Controlled read-only originals outside the workspace require no relocation or
  source-volume-encryption evidence, but must pass approved-path,
  least-privilege, containment, applicable signature/type, before/after
  workbook/source-inventory SHA-256, and no-write checks.
- The official workbook SHA-256 is identical before and after each read.
- Every included source has one explicit reviewed STT mapping to a matching
  authoritative official-workbook row and valid workbook truth or approved
  ledger truth; every excluded layout has an
  explicit reviewed exclusion. Missing, ambiguous, unmatched, inferred, or
  silently omitted joins fail closed and make the group ineligible.
- Every ledger resolution records reason category, workbook snapshot digest,
  ledger version, approval state/time, and opaque case/STT reference; raw values
  remain private. Compute ledger SHA-256 from canonical payload excluding any
  digest field and store it once in the companion manifest/seal. The seal binds
  source-inventory digest, workbook digest, ledger version/digest, and precedence
  algorithm. Source inventory covers source byte hashes, explicit STT mappings,
  layout dispositions, and dedupe/group membership. Any source
  bytes/mapping/layout/grouping or workbook/ledger/resolution change invalidates
  candidates/sample/seal/reviews/metrics and requires regeneration/reapproval.
- Duplicate source hashes collapse within one person group, and one STT/person
  group can appear in only one partition regardless of source-byte differences.
- Sealing fails below 220 eligible real person groups remaining after hash
  dedupe, person/STT grouping, layout rejection, reconciliation, encryption,
  and path gates, and always selects exactly 200 groups with counts 120/30/50;
  surplus groups are buffer only.
- Only fully reconciled conflict groups are present as train-only pins.
- Every confirmed label has complete primary review metadata. All three target
  labels have complete secondary metadata from a different reviewer for all 50
  holdout cases, exactly 24 of 120 non-conflict train cases, and exactly 6 of 30
  non-conflict dev cases; conflict or already double-reviewed cases cannot
  enter or replace the train/dev sample.
- The secondary sample is selected from sealed case ids and partition before
  labels or predictions are opened, persists its algorithm version and seed
  digest, ordered membership, and sample digest, reproduces from identical
  inputs, and fails closed on sample digest mismatch or tampering.
- Conflict roles are pairwise distinct after normalization; the
  official-record owner is never primary/secondary for that conflict case.
- US-075 cannot complete below 200 human-verified nonblank real CCCD labels or
  before two-layer review covers all three target labels for the required
  50/24/6 cases.
- Invalid confirmed labels, formula cells, duplicate/unexpected rows, seal
  tampering, sample tampering, missing/extra/moved sample rows, normalized
  primary/secondary equality, path escape, or workbook mutation fail closed.
- Missing and invalid predictions are never dropped from exact-match or CER.
- Fine-tuning cannot start before a frozen-baseline dev run. A baseline pass
  skips it; invalid crop/layout/preprocessing mismatches require a deterministic
  versioned fix and fresh baseline rerun; only valid-crop recognition errors may
  train.
- Raw values never enter tracked files or terminal summaries.
- Holdout custody/ACL is coordinator-owned; technical/tuning roles have no
  row-level or diagnostic access; coordinator is primary and the designated
  distinct human is secondary reviewer for all three labels; and the frozen
  manifest-bound per-OS bundle receives one atomic cross-OS event only.
- Superseded project-controlled OCR artifacts are purged within 90 days of
  recorded `superseded_at`. Only aggregate non-PII tombstones remain, and a
  second distinct human verifies zero scoped artifacts and zero temp/backup
  residue. Current plus at most one prior bundle is allowed only within the
  window; failure/partial purge blocks release and next data reuse.

## Work Phases

1. Acquire same-layout real QNDB scans from the official-record
   owner/coordinator; inventory sources, capture hashes, validate explicit
   reviewed STT mappings against matching authoritative official-workbook rows,
   and record reviewed layout exclusions without emitting values.
2. Build the person-group ledger, deduplicate source hashes, and refuse
   unresolved identity/grouping conflicts. Canonicalize source byte hashes,
   explicit STT mappings, layout dispositions, and dedupe/group membership into
   the source-inventory digest.
3. Reconcile the 16 conflicts through two independent scan reads and
   official-record-owner confirmation, recording outcomes only in the private
   ledger. Validate pairwise-distinct normalized roles and exclude incomplete,
   disputed, or role-colliding groups. Apply ledger truth only for approved
   blank/invalid/conflict resolutions; otherwise use valid matching workbook
   truth. Persist reason, workbook snapshot digest, ledger version, approval
   state/time, and opaque case/STT reference in resolution rows. Compute the
   canonical-payload ledger digest excluding any digest field and store it once
   in the companion manifest/seal.
4. Continue acquisition until at least 220 eligible real groups remain after
   hash dedupe, person/STT grouping, layout rejection, reconciliation,
   encryption, and path gates. Then deterministically select the exact
   200-person cohort and seal the 120/30/50 group assignments. Keep all surplus
   groups outside the seal and metrics; record aggregate acquisition counts only.
5. Before labels or predictions are opened, select all 50 holdout cases plus
   exactly 24 of 120 non-conflict train and 6 of 30 non-conflict dev cases for
   secondary review from sealed case ids and partition. Exclude conflict and
   already double-reviewed cases from the train/dev pool, persist algorithm
   version, seed digest, ordered membership, and sample digest; prove identical
   inputs reproduce identical membership and fail closed on sample digest
   mismatch or tampering.
6. Generate partition-specific review workbooks with strict text cells and
   private atomic writes; generate the current-corpus preview separately.
7. Complete primary review for every label and distinct secondary review of all
   three target labels for the required 50/24/6 cases; enforce the conflict
   owner prohibition and fail rather than accept invalid confirmed labels.
8. Evaluate through exact row reconciliation, retaining missing/invalid
   predictions as failures in exact match and CER. The coordinator alone runs
   one atomic blinded event: one execution of the frozen manifest-bound bundle
   on Ubuntu 24.04 and one on Windows 11 against identical sealed inputs, parity
   comparison, then one aggregate metric computation/pass-fail. For the
   downstream review-only pilot, require exactly 50 cases, exact-match counts of
   at least `49/50` `citizen_id`, `48/50` `birth_date`, and `45/50` canonical-
   normalized `full_name`, zero processing/path failures, and exact row
   reconciliation with no missing row. Report aggregate CER without making it a
   second pass gate, and keep human review mandatory with no automatic personnel
   write. In the downstream app, always display `citizen_id`, `birth_date`, and
   `full_name`; require separate explicit confirmation for each `Cần kiểm tra`
   field before row commit; allow one row-level confirmation for all remaining
   `Rõ` fields; and after any edit clear that field's OCR status/confidence, set
   provenance to `user-edited`, and require reconfirmation. In that same blinded
   aggregate event, require 100% precision among
   `Rõ` outputs for each target field; one false `Rõ` fails and retires all 50
   cases. Require `Rõ` coverage of at least `40/50` `citizen_id`, `40/50`
   `birth_date`, and `35/50` canonical-normalized `full_name`; correct outputs
   marked `Cần kiểm tra` do not count toward coverage. Release only aggregate
   per-field counts, precision, coverage, and pass/fail. For downstream
   performance/parity proof, each OS uses one fresh CPU-only process over the
   ordered 50 cases with no warmup discard; monotonic E2E timing includes first
   model load and ends at the complete structured result, p95 is nearest-rank
   item 48, and failures remain failures. Sample summed main-plus-descendant
   resident/working-set memory no more than 100 ms apart for the whole run and
   enforce the exact `4,000,000,000`-byte cap; crash or incomplete telemetry
   fails.
   Compare canonical result bytes across Ubuntu/Windows for the fixed result
   fields and aggregate metrics, keeping timing/RAM/OS fingerprints separate.
9. Run deterministic, workbook-integrity, LibreOffice, privacy, ignore, and
   containment proof plus BitLocker Windows and LUKS Ubuntu/Linux destination-
   workspace preflight proof before recording aggregate evidence.
10. Keep US-075 open until at least 200 real CCCDs are nonblank and human
    verified and all required 50/24/6 cases have complete two-layer review.
11. When a dataset seal is superseded, record `superseded_at`; within 90 days
    purge rendered pages/temp crops, candidates, workspace mappings,
    reconciliation/review XLSX, labels, predictions, and seal/private manifests.
    Retain only aggregate tombstones and obtain distinct second-human
    zero-artifact/no-residue verification. On BitLocker/LUKS SSDs, record
    logical-deletion and absence/readback proof without claiming overwrite or
    secure erase.

## Stop Conditions

Pause rather than weaken proof if:

- An STT mapping or layout disposition is missing, duplicated, ambiguous,
  unmatched, inferred, or unreviewed; filename text, file ordinal, OCR output,
  fuzzy matching, and name matching are never accepted as STT or truth proof.
- A path escapes the approved local root, a generated artifact is not ignored,
  output cannot be written atomically/private, or the destination lacks
  OS-volume-encryption evidence.
- Any write would occur before destination-workspace encryption proof or would
  create an unencrypted temp/copy; or an original authoritative source/workbook
  lacks approved-path, read-only least-privilege, containment, applicable
  signature/type, before/after digest, or no-write proof.
- One source hash maps to conflicting people, or one person/STT group would
  cross partitions.
- A conflict lacks either independent scan read, lacks official-record-owner
  confirmation, has missing/overlapping normalized roles, assigns the owner as
  primary/secondary, remains disputed, or would enter a partition before resolution.
- Fewer than 220 eligible real person groups exist after all eligibility gates,
  or the exact 200-person 120/30/50 assignment cannot be reproduced.
- A reviewer would need to guess a label.
- Primary review is incomplete; secondary review does not cover all three
  target labels for all 50 holdout, exactly 24 of 120 non-conflict train, and 6
  of 30 non-conflict dev cases; a conflict/already-double-reviewed case is
  counted toward 24/6; normalized reviewers match; or fewer than 200 CCCDs are
  nonblank and verified.
- The secondary sample was selected after labels or predictions were opened,
  does not reproduce from sealed case ids and partition plus the persisted
  algorithm version and seed digest, or has a missing, extra, moved, or
  tampered row.
- Row reconciliation is not exact, a confirmed label is invalid, or a missing
  or invalid prediction would be excluded from metrics.
- Holdout access is unauthorized or exceeds the time-bounded reviewer ACL;
  export/copy, per-row disclosure, retry, rerun, partial re-evaluation, per-OS
  tuning feedback, third execution, or other diagnostic feedback occurs; a
  bundle/digest changes; a completed event fails any metric gate; an execution
  is interrupted; or technical/tuning roles gain row-level holdout access.
  Retire all 50 cases, forbid their use in train/`active_train` or row-level
  diagnostics/error analysis in this goal/release cycle, and start a replacement
  cycle only after explicit user approval with 50 fresh real cases group-
  disjoint from every current or historical train, dev, `active_train`, and
  holdout group.
- Any operation would modify the official workbook, expose raw PII, or treat a
  preview workbook as evaluable.
- A group lacks valid workbook truth or complete approved ledger truth, a ledger
  override lacks pairwise-distinct out-of-band-confirmed roles, or any workbook,
  ledger, or resolution change is not followed by invalidation and regeneration
  of candidates, sample, seal, reviews, and metrics.
- Source bytes, explicit STT mapping, layout disposition, or dedupe/group
  membership changes without source-inventory digest invalidation and full
  regeneration/reapproval; or a ledger digest includes or is repeated inside
  its own resolution payload.

- Retention exceeds current plus one prior inside the 90-day window, a prior
  reaches 90 days, purge is failed/partial, tombstones expose non-aggregate
  details, or post-purge inventory finds any scoped artifact or temp/backup
  residue.
- `active_train` overlaps any sealed/prior partition or holdout group, includes
  holdout input/truth/prediction, has crop count other than 50, invalid label,
  missing required review, manifest/digest tamper, or attempts a second round
  without a new user-approved release cycle.
- Fine-tuning starts without the frozen-candidate dev gate; holdout opens for
  more than one candidate or before the exact 30/30, 29/30, and 27/30 thresholds
  plus zero missing/invalid predictions and processing failures pass; passing
  candidates are not ranked before holdout by higher `citizen_id`, higher
  `birth_date`, higher canonical-normalized `full_name` exact match, lower
  aggregate CER, smaller total uncompressed logical manifest bytes, smaller
  signed archive bytes, lower CPU p95, then the lexicographically smaller
  SHA-256 manifest digest; either size exceeds `1,500,000,000` bytes; identical
  manifest digests are not
  deduplicated; the selected candidate, manifest digest, and manifest are not frozen;
  holdout results influence selection; metric definitions, upstream weights, or
  ordering change after holdout results; a passing baseline is ignored; a
  preprocessing defect is used as training data; a
  model/runtime/configuration/preprocessing change reuses old dev metrics or
  holdout authorization; or a non-recognition error enters training.
- A dev status threshold does not maximize `Rõ` coverage subject to 100%
  precision, an equal-coverage tie does not select the higher threshold, the
  selected thresholds provide less than `24/30` `citizen_id`, `24/30`
  `birth_date`, or `21/30` canonical-normalized `full_name` dev `Rõ` coverage,
  or thresholds change after the pre-holdout freeze.

Synthetic ledger precedence, canonical ledger/source-inventory binding, and
stale candidate/split/review invalidation are implemented. Real ledger
reconciliation, authenticated approval/dataset-seal evidence, holdout custody/
ACL support, blinded one-shot evaluation, compromise retirement, and active-
learning implementation remain pending. Current story verification does not
prove those governed contract items.
Downstream fine-tune-trigger, deterministic pre-holdout candidate ranking,
one-candidate freeze, no-holdout-selection, and mismatch-taxonomy proof are also
pending and are not US-075 completion evidence.
