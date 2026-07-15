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
  containment, one explicit reviewed STT mapping to a matching authoritative
  official-workbook row, and either valid workbook truth or approved
  reconciliation-ledger truth under the precedence rule. It has no unresolved
  hash/person conflict or unreviewed layout disposition. Missing, ambiguous,
  unmatched, inferred, or unresolved cases are ineligible.
- **Reconciliation ledger:** a local, private, git-ignored record of two
  independent scan reads, official-record-owner confirmation, resolution
  status, normalized role identities, reason category, workbook snapshot
  digest, ledger version, approval state/time, opaque case/STT reference, and
  audit metadata. Its SHA-256 digest is computed from canonical ledger payload
  excluding any digest field and stored once in the companion manifest/seal,
  not in resolution rows. It supplies OCR dataset/evaluation truth only for
  approved blank/invalid/conflict resolutions and never updates or replaces the
  official business record.
- **Candidate cohort:** exactly 200 eligible person groups. Only fully
  reconciled conflict groups may be pinned train-only; incomplete or disputed
  groups are excluded before deterministic ranking.
- **Operational intake pool:** at least 220 eligible real person groups after
  hash dedupe, person/STT grouping, layout exclusions/rejection, ground-truth
  reconciliation, OS-volume-encryption preflight, and path/containment gates.
  Surplus groups are acquisition buffer and have no partition or metric
  membership.
- **Sealed split:** immutable group-level assignments of exactly 120 train, 30
  dev, and 50 holdout groups. Fully reconciled conflict pins are train-only.
- **Review row:** one opaque case id, person group, target field, candidate,
  confirmed label, partition, primary review metadata, and required secondary
  review metadata.
- **Reviewed exclusion:** an explicit non-evaluable ledger row; it is never a
  silently missing candidate or label.
- **Holdout custody:** the data coordinator is sole custodian and ACL owner for
  a separate BitLocker/LUKS area containing holdout inputs/crops, row-level
  truth, predictions, review workbooks, and evaluation outputs. Only a
  time-bounded designated secondary reviewer may additionally access it for
  review; export/copy is forbidden. The coordinator is primary reviewer and the
  designated distinct human is secondary reviewer for all three target labels.

The target fields are `citizen_id`, `birth_date`, and `full_name`. Exact-match
evaluation uses one versioned field canonicalizer applied with identical rules
to each confirmed label and prediction before metrics. `citizen_id` accepts
exactly 12 ASCII digits, preserves leading zeroes, and forbids spaces,
separators, or automatic correction. `birth_date` accepts only a valid Gregorian
date serialized exactly as `dd/MM/yyyy` with leading zeroes.

`full_name` canonicalization performs Unicode NFC normalization, trims leading
and trailing whitespace, collapses every internal whitespace run to one ASCII
space, and uppercases while preserving Vietnamese diacritics, hyphens, and token
order. It never strips accents or applies fuzzy matching or spelling correction.
Exact match compares canonical outputs. An invalid confirmed label fails the
run; an invalid prediction remains a mismatch. Freeze the canonicalizer version
with metric definitions. Executable proof is pending, and this downstream model-
evaluation contract does not determine US-075 completion.

## Application Flow

```text
approved local sources + reviewed STT map/exclusions + predictions
  -> additional same-layout real QNDB scans from official-record owner/coordinator
  -> containment checks and source SHA-256 inventory
  -> read-only official-workbook join with before hash
  -> byte-hash dedupe, then person/STT grouping
  -> two independent scan reads + official-record-owner confirmation
  -> private reconciliation ledger; unresolved conflicts excluded
  -> dataset truth precedence: approved ledger override or valid workbook truth
  -> eligible group ledger and reconciled train-only pins
  -> deterministic exact-200 cohort selection
  -> sealed 120 train / 30 dev / 50 holdout assignment
  -> deterministic secondary sample from sealed case ids + partition
  -> separate private train/dev/holdout review workbooks
  -> primary review everywhere + distinct secondary review for 50/24/6 cases
  -> technical owner submits frozen manifest binding per-OS bundle digests
  -> atomic event: one Ubuntu run + one Windows run on identical sealed inputs
  -> parity comparison
  -> aggregate field metrics/digests + pass/fail only
  -> official-workbook after hash and privacy proof
```

Before the cohort gate passes, the candidate path may instead write one
`preview` workbook. Preview metadata is distinct from a seal, contains no valid
partition assignment, and is rejected by evaluation.

## Grouping And Split Invariants

1. Resolve source paths within the approved source root and hash source bytes.
2. Validate every included page/side against exactly one reviewed STT mapping.
   Require the STT to match one authoritative official-workbook row; reject
   inference from filename text, file ordinal, OCR output, fuzzy matching, or
   name matching. Missing, ambiguous, or unmatched STT fails closed.
3. Apply only explicit reviewed layout exclusions; do not infer or silently
   drop an exclusion.
4. Collapse byte-identical source hashes, then merge all hashes sharing one STT
   into one person group.
5. Fail if one source hash maps to conflicting STTs or if mapping/grouping is
   otherwise ambiguous.
6. Canonicalize source byte hashes, explicit STT mappings, layout dispositions,
   and dedupe/group membership into one source-inventory digest.
7. Before applying approved dataset-truth precedence, reconcile each conflict
   without guessing or inference: require two independent scan reads and
   confirmation by the person responsible for the authoritative official
   record, then write the outcome only to the private ledger.
8. For an explicit STT, use approved ledger truth only when workbook CCCD is
   blank, invalid, or conflicts; otherwise use valid matching workbook truth.
   The override requires complete approved `scan_reader_1`, `scan_reader_2`, and
   `official_record_owner` roles pairwise distinct after normalization and
   confirmed out of band. Unresolved cases remain ineligible.
9. Normalize identities and require `scan_reader_1`, `scan_reader_2`, and
   `official_record_owner` to be pairwise distinct. The scan readers may be the
   case's primary/secondary dataset reviewers; the owner may be neither.
10. Exclude incomplete, disputed, or role-colliding groups from eligibility and
   every partition; unresolved disagreement fails closed.
11. Continue collection from the official-record owner/coordinator until at
   least 220 eligible real person groups remain after hash dedupe, person/STT
   grouping, layout rejection, reconciliation, encryption, and path gates. Stop
   before seal when fewer exist; never lower the gate to 200. Deterministically
   select exactly 200 and assign 120 train, 30 dev, and 50 holdout groups.
   Surplus groups remain outside the seal and metrics. Record aggregate
   acquisition counts only.
12. Persist the cohort algorithm/version, seed digest, candidate digest, group
   membership, row order, and split digest in the private seal. Prove the
   official-workbook digest separately before and after every read. Bind the
   seal to the source-inventory digest, workbook digest, ledger version/digest,
   and precedence algorithm. Any source bytes, mapping, layout, grouping,
   workbook, ledger, or resolution change invalidates candidates, sample, seal,
   reviews, and metrics and requires regeneration/reapproval.
13. Repeating the same canonical inputs and seed must reproduce the same 200
   groups, assignments, opaque ids, row order, and seal digest.
14. Before labels or predictions are opened, deterministically select secondary
   review membership from sealed case ids and partition: all 50 holdout cases,
   exactly 24 of 120 non-conflict train cases, and exactly 6 of 30 non-conflict
   dev cases.
   Exclude conflict and already double-reviewed cases from the train/dev pool;
   they cannot replace any required 24/6 case. Persist the sample algorithm
   version, seed digest, ordered membership, and sample digest. The same sealed
   ids, partitions, algorithm version, and seed digest must reproduce the same
   sample.

## Interface Contract

`tools/ocr-paddle/review_benchmark.py` provides candidate generation,
`seal-split`, partition-specific `review-xlsx`, non-evaluable `preview-xlsx`,
and `evaluate` operations plus a synthetic self-test.

Synthetic candidate tooling implements approved-ledger precedence, canonical
ledger/source-inventory bindings, and stale candidate/split/review invalidation.
Ledger role strings and approval markers remain procedural metadata, not
authentication; real reconciliation and approved dataset-seal evidence remain
pending.

Executable holdout custody/ACL enforcement, blinded one-shot evaluation,
compromise retirement, and corresponding self-test support also remain pending;
current verification is not proof of this overall model/release and
dataset-access gate.

Commands fail closed on path escape, a non-ignored output, overwrite, workbook
mutation, formula cells, non-text protected fields, missing/duplicate mappings,
unreviewed exclusions, hash/STT conflicts, missing pins, insufficient eligible
groups, split/digest mismatch, row mismatch, invalid confirmed labels, or
incomplete reviewer metadata. Missing, extra, or moved sample rows, sample
tampering, and equal normalized primary/secondary reviewers also fail closed.
Before any write, preflight also fails unless the project-controlled mutable OCR
workspace destination has BitLocker or LUKS evidence. No unencrypted temp/copy
may be created.

Every PII-bearing generated artifact and mutable input such as maps, labels,
predictions, and review workbooks must resolve inside the approved ignored local
encrypted workspace. This includes copied scans/pages/crops/temp, candidate and
reconciliation ledgers, seal/manifests, training data/checkpoints, and
outputs/bundles. Original authoritative scans and the official workbook may
remain in approved controlled read-only storage outside that workspace without
relocation or source-volume-encryption evidence. Originals require explicit
approved paths, least-privilege read-only access, path/symlink containment,
signature/type validation as applicable, before/after SHA-256 for workbook and
source inventory, and proof of no writes.

## Data Model

No database or official workbook change. Candidate ledgers, reviewed
exclusions, source hashes, person groups, seal, seed, predictions, review
workbooks, and metrics remain in ignored local OCR data paths.

The data coordinator owns retention/purge. A recorded `superseded_at` starts a
90-day clock for a dataset seal or model version. Purge scope includes only
project-controlled OCR working copies/artifacts and superseded bundles:
rendered pages/temp crops, candidates, workspace-copied mappings,
reconciliation/review XLSX, labels, predictions, seal/private manifests, and
obsolete addon/model bundles when applicable. Authoritative source scans in the
record system and the official workbook are excluded from deletion.

The tombstone contains only supersession/purge timestamps, artifact-category
counts, pre-purge aggregate digest(s), and verifier approval; it contains no
values, reviewer identities, filenames, or private paths. A second distinct
human verifies post-purge inventory has zero in-scope artifacts and no
temp/backup residue. On BitLocker/LUKS SSDs, verified purge is logical deletion
plus absence/readback-inventory proof, not physical overwrite or secure erase.
Only the current bundle and at most one prior may exist within the 90-day
window; the prior expires at day 90. Failure/partial purge fails closed and
blocks release and next data reuse. Model/app bundle purge remains downstream
and outside US-075 completion.

Train, dev, and holdout use separate workbooks. Each workbook carries partition
and seal metadata and contains exactly the expected case rows for that
partition. A preview workbook carries `preview` metadata and cannot be accepted
as train, dev, or holdout. The private sample manifest carries the algorithm
version, seed digest, ordered case membership, and sample digest without labels
or predictions.

Downstream, an auxiliary `active_train` manifest may exist for exactly one
optional round only after the fine-tuning path is triggered and its initial dev
evaluation. It contains exactly 50
verified `citizen_id` or `birth_date` crop examples from new/surplus real groups
disjoint from every sealed 200 group and all prior partitions/holdouts. It
records source hash, STT, group id, field, crop digest, label-review metadata,
selection algorithm/version/seed, and `active_train` digest. Multiple fields may
share one active group, but total crops remain 50 and no active group overlaps a
sealed group.

All identifiers, dates, names, candidates, labels, reviewer ids, timestamps,
digests, and control values are explicit text cells. The writer emits no
formulas, formula-like user text remains a text value, and the reader rejects
any formula cell or unexpected typed value in protected columns.

Outputs are built as owner-private temporary files inside the destination root,
flushed, and atomically published without overwriting an existing artifact.
Temporary files are removed on failure. On POSIX, directories are owner-only
and PII-bearing files are mode `0600`.

The ignored mutable workspace and everything written into it must reside on an
OS-encrypted volume. This design does not introduce custom encryption, per-file
passwords, or password-protected XLSX; those would complicate recovery and break
the required direct LibreOffice review flow.

## Review And Evaluation Rules

- Every expected sealed case appears exactly once in its partition workbook.
  Extra, duplicate, moved, or missing cases fail reconciliation.
- Every confirmed train, dev, and holdout label has a primary reviewer id and
  timestamp. Reviewer identity is normalized only for equality checks.
- All three target labels have a secondary reviewer id and timestamp distinct
  from the primary reviewer for all 50 holdout cases, exactly 24 non-conflict
  train cases of 120, and exactly 6 non-conflict dev cases of 30.
- Conflict and already double-reviewed cases are excluded from the train/dev
  sampling pool and cannot replace a required sample case.
- Secondary sample membership is derived before label or prediction content is
  opened. Missing, extra, duplicate, or moved sample rows, a sample digest or
  membership mismatch, and normalized primary/secondary equality fail closed.
- For a conflict case, normalized `scan_reader_1`, `scan_reader_2`, and
  `official_record_owner` identities are pairwise distinct. The scan readers may
  act as primary/secondary reviewers for that case; the owner may not.
- Reviewer ids in the XLSX are self-declared audit metadata. String inequality
  prevents an accidental same-name entry but does not authenticate a person;
  distinct-human review and final approval are verified out of band.
- An exclusion is explicit and reviewed; it cannot masquerade as a blank label.
- Conflict reconciliation never silently prefers scan or workbook. Both
  independent scan reads and official-record-owner confirmation are required;
  incomplete, disputed, or role-colliding cases remain outside eligibility.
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
- The downstream review-only pilot holdout gate evaluates exactly 50 cases and
  passes only with at least `49/50` `citizen_id`, `48/50` `birth_date`, and
  `45/50` canonical-normalized `full_name` exact matches, zero processing/path
  failures, and exact row reconciliation with no missing row. Missing or invalid
  field predictions remain mismatches and are never dropped. Aggregate CER is
  reported but is not an additional pass gate. Passing never permits an
  automatic personnel write; human review remains mandatory. This gate does
  not determine US-075 completion.
- The same blinded aggregate event applies the holdout utility gate. Every
  target field has 100% precision among outputs marked `Rõ` under the existing
  exact-match rule, including canonical normalization for `full_name`; one
  false `Rõ` fails the gate and retires all 50 holdout cases. On exactly 50
  cases, `Rõ` coverage is at least `40/50` `citizen_id`, `40/50` `birth_date`,
  and `35/50` canonical-normalized `full_name`. Correct outputs marked
  `Cần kiểm tra` do not count toward `Rõ` coverage. Only aggregate per-field
  counts, precision, coverage, and pass/fail leave the holdout area. This gate
  does not determine US-075 completion.
- A sealed cohort is not complete until all 200 CCCD labels are nonblank, valid,
  real, and primary verified, and all three target labels have distinct
  secondary review for the required 50 holdout, 24-of-120 train, and 6-of-30 dev
  cases.
- Technical/model owners and tuning operators cannot access row-level holdout
  inputs, truth, predictions, mismatches, or error categories before or after
  evaluation. They submit a frozen manifest binding per-OS bundle digests.
- Exactly one atomic blinded evaluation event executes the bundle once on
  Ubuntu 24.04 and once on Windows 11 against identical sealed inputs, compares
  parity, then computes aggregate metrics/pass-fail once. Only aggregate field
  metrics/digests and pass/fail leave the holdout area.
- No retry, rerun, partial re-evaluation, per-OS tuning feedback, or third
  execution is allowed. A completed metric-gate failure, interruption,
  bundle/digest change, unauthorized access, ACL breach, export/copy, per-row
  disclosure, repeated evaluation, diagnostic feedback, or other compromise
  retires all 50 cases. Retired cases never enter train or `active_train`, and
  no row-level diagnostics/error analysis is performed or released from them in
  this goal/release cycle. Only explicit user approval may start a replacement
  cycle with 50 fresh real cases group-disjoint from every current or historical
  train, dev, `active_train`, and holdout group. Access/evaluation evidence is
  aggregate-only with no identities or private paths.

## Downstream Fine-Tune Trigger

Freeze and digest the baseline model, runtime, configuration, and deterministic
preprocessing before the first complete 30-case dev run. Holdout authorization
binds exactly one deterministic frozen candidate and requires `citizen_id`
exact `30/30`, `birth_date` exact at least `29/30`, canonical-normalized
`full_name` exact at least `27/30`, zero missing or invalid predictions, and zero
processing failures. Before holdout access, rank all candidates passing every
dev gate after deduplicating identical SHA-256 manifest digests. Rank the
remaining distinct candidates by the fixed lexicographic tuple: descending
`citizen_id` exact match, descending `birth_date` exact match, descending
canonical-normalized `full_name` exact match, ascending aggregate CER, ascending
total uncompressed logical manifest bytes, ascending signed archive bytes,
ascending CPU p95, then ascending lexicographic SHA-256 manifest digest. Both
size values first satisfy their independent `1,500,000,000`-byte gates. Freeze
the unique selected candidate, manifest digest, and manifest.
Holdout results evaluate only that frozen candidate and never participate in
model selection, ranking, tuning, or replacement. The metric definitions, any
upstream weights, complete tuple order, and manifest digests are frozen before
holdout and cannot change after holdout results. A selected baseline skips
fine-tuning.
On failure, classify dev mismatches first. Invalid crop, layout, or deterministic-
preprocessing output is a preprocessing defect: version the fix, bind new
digests, invalidate prior dev predictions/metrics and holdout authorization, and
rerun the full dev gate. It cannot become training evidence. Fine-tuning may use
only recognition errors whose crops are valid. Any model, runtime,
configuration, or preprocessing change returns the candidate to dev; no other
candidate inherits the authorization. Holdout data remains outside this
decision path. Implementation and proof are downstream and do not affect US-075
completion.

## Downstream Field Review Status

The downstream model/UI contract is fail-closed: every field starts as
`Cần kiểm tra`. It becomes `Rõ` only when the layout is supported, the crop is
valid, the field format is valid, and confidence meets that field's threshold.
For each field, dev-only calibration selects the threshold that maximizes `Rõ`
coverage subject to 100% precision; equal maximum coverage selects the higher
threshold. Before holdout, the selected thresholds must produce dev `Rõ`
coverage of at least `24/30` `citizen_id`, `24/30` `birth_date`, and `21/30`
canonical-normalized `full_name`. Thresholds are frozen with the selected model,
runtime, configuration, and preprocessing before holdout. Unsupported layout,
invalid crop or format, low confidence, or abstention remains `Cần kiểm tra`.
Manual override cannot promote a field to `Rõ`. This is not a US-075 completion
gate.

The review UI always renders `citizen_id`, `birth_date`, and `full_name`. Row
commit is blocked until each field still marked `Cần kiểm tra` has its own
explicit confirmation. All fields still marked `Rõ` may share one row-level
confirmation. A user edit clears the edited field's OCR status and confidence,
sets provenance to `user-edited`, and makes that field require reconfirmation.
No OCR result is written automatically to personnel. These are downstream UI
rules and do not change US-075 completion.

## Downstream Supported-Layout Fingerprint

Approved supported-layout fingerprints form a versioned frozen allowlist. A
page matches an allowed fingerprint only when it is A4 portrait within 3%
aspect-ratio tolerance, any automatic rotation is a multiple of 90 degrees,
residual skew after deskew is at most 3 degrees, and every required landmark's
horizontal and vertical offsets from its fingerprint position are at most 3%
of page width and height, respectively. A3, stitched,
missing-landmark, and unknown layouts fail closed and require a rescan. No force
override exists. Each new layout requires a separately validated and released
fingerprint before allowlist admission. This downstream pipeline gate is
outside US-075 completion.

## Downstream Active Learning

Every active crop requires primary review. One independent secondary reviewer,
distinct from the primary after normalized identity checks, reviews all exactly
50 crops and their field/label assignments. Missing review, equal normalized
reviewer identity, or review failure blocks execution and fails closed. Active
examples may train only, never dev/holdout/baseline comparison/release metrics.
They do not change the 220-to-200 selection or 120/30/50 seal. Current, old, and
retired holdout input/truth/prediction are forbidden. Overlap, count other than
50, invalid label, manifest/digest tamper, or missing required review fails
closed. Exactly one round is allowed; another requires a new user-approved
release cycle. Implementation and proof remain downstream pending and outside
US-075 completion.

## UI / Platform Impact

None in the product app. LibreOffice must open each train, dev, holdout, and
preview workbook without repair, password prompts, or formula prompts.
Acceptance proof covers BitLocker volume detection on Windows and LUKS volume
detection on Ubuntu/Linux for the destination mutable workspace before any
artifact is written; it does not require encryption evidence for controlled
read-only originals outside that workspace.

## Downstream Signed Package Lifecycle

The package trust root is a public key and `key_id` pinned by the app; its
private signing key stays offline. Each package carries one canonical all-file
manifest enumerating every logical file by normalized relative path, byte
length, SHA-256 digest, role, and compatibility declaration, plus a detached
RSA-PSS/SHA-256 signature over the canonical manifest bytes. Verification
rejects unsigned or invalid manifests, unknown keys, duplicate or unsafe paths,
extra or missing files, and any length or digest mismatch.

Only offline signed import is accepted. A candidate is unpacked to staging,
fully verified for signature, contents, compatibility, and size, then executes
its packaged self-test. The active pointer changes atomically only after all
checks pass. The lifecycle retains at most the current package and one signed
compatible prior, within the retention window. Rollback is available only to
the technical owner, is audited, targets that prior package, and cannot bypass
or reinstate invalid approvals.

The signed archive and the sum of uncompressed logical files in the manifest
each have an independent hard maximum of `1,500,000,000` bytes. Logical size
includes model, runtime, configuration, layout data, licenses, and metadata.
Nothing may trigger a hidden first-run model download, installation, or cache
warmup/population; every required runtime byte is a manifest-listed file. This
package design is downstream and does not
change US-075 completion.

Product app/addon runtime proof remains downstream and outside US-075
completion. `LOQ` names the current Lenovo LOQ 15IRX9 working machine; it is not
a hardware class or customer minimum. Pilot release requires CPU-only Ubuntu
24.04/Windows 11 prediction parity on that LOQ from identical sealed/canonical
inputs. Canonical model, configuration, supported-layout fingerprint, and
canonicalizer identities must match. The OS-specific `win-x64` and `linux-x64`
runtime/RID bundles each have their own signed digest, and both digests are bound
into one release manifest; runtime binary digests need not be identical. Each OS
must meet p95 at or below 5 seconds/page, peak RAM at or below exactly
`4,000,000,000` bytes, and zero processing/path failures.

Each OS benchmark uses one fresh CPU-only process for the canonical ordered 50
cases, with no warmup or discarded case. For each case, a monotonic E2E timer
starts before input read/render and ends after normalized values, confidence,
status, and the complete structured result; the first case includes the first
model load. Human UI/review time is excluded. Sort all 50 durations ascending;
p95 is nearest-rank item 48. Failed, missing, or incompletely timed cases remain
failures and cannot be dropped, replaced, or retried.

Whole-run memory sampling occurs no more than 100 ms apart. Each sample sums the
main process and every descendant's resident-set bytes on Ubuntu or working-set
bytes on Windows; the maximum sum is peak RAM. External OS page cache is
excluded. Crash, a missing descendant, or incomplete telemetry fails. Canonical
Ubuntu and Windows result bytes must match byte-for-byte for case/field order,
normalized values, status, confidence integer `0..10000`, layout, abstention,
error codes, and aggregate metrics. Timing, RAM, and hardware/OS/power-mode
fingerprints remain separate evidence.

Every actual customer machine separately must pass fully offline E2E under the
same fresh-process timing, exact-byte RAM, telemetry, and zero-failure protocol
on its real OS/hardware. Neither pass substitutes for or redefines the other.
The addon must satisfy both independent `1,500,000,000`-byte package limits;
existing data/security gates remain unchanged.

Ship the CPU-only pilot as `win-x64` and `linux-x64` RID bundles. ARM64 remains
out of scope until an actual customer needs it; that demand creates a separate
ARM64 RID bundle requiring the full validation and customer acceptance. The
redistribution-license allowlist is MIT, BSD-2-Clause, BSD-3-Clause, Apache-2.0,
ISC, Python-2.0, and CC0, plus a verified commercial model license that permits
offline redistribution. Block unknown, research-only, noncommercial, GPL,
AGPL, SSPL, and any license with unapproved obligations. Bind the complete SBOM,
license texts, required notices, and shipped bundle digests in a signed release
manifest. Runtime downloads are forbidden.

Downstream release authorization requires three normalized,
out-of-band-confirmed, pairwise-distinct humans. The data coordinator approves
dataset/review/reconciliation/retention-purge gates; the technical owner
approves model metrics, security, offline operation, addon integrity, LOQ
cross-OS parity, and each customer-machine gate; the final user/product owner
approves automated UI results and UAT. The reusable release manifest binds the
dataset seal, model, runtime, configuration, addon, app build, supported-layout
fingerprints, each RID bundle with its signed digest, and signed SBOM/license
evidence. A separate
per-customer deployment manifest references the release digest and binds that
customer's machine evidence, acceptance, and approval. A new customer requires
separate deployment acceptance and approval without changing the release when
bound digests and configuration remain unchanged. Any change to a bound dataset
seal, model, runtime, configuration, addon, app build, supported-layout
fingerprint, RID-bundle identity/digest, or SBOM/license evidence invalidates the
relevant approval and creates a new release. Missing, expired, revoked,
rejected, role-colliding, or unbound approval blocks its release or deployment.
Evidence stores only role/status/timestamp/manifest digest and no PII/private
paths. These downstream gates do not change US-075 completion.

For each customer-machine deployment, the technical owner approves installation,
bundle digest, fully offline E2E, p95, RAM, path, and security evidence. The
final user/product owner approves UAT on that exact machine. The deployment
inherits data-coordinator approval through the bound release and dataset digests
when those digests are unchanged. Any change to that release-bound set creates a
new release and requires fresh
approvals from all three release roles. This downstream deployment approval gate
does not affect US-075 completion.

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
5. Allowing fully reconciled conflict groups into dev/holdout was rejected
   because their earlier reviews have influenced development; they are
   train-only.
6. Treating the current corpus as evaluation evidence was rejected because it
   does not yet satisfy the exact cohort and human-review completion gates.
7. Dropping missing/invalid predictions or invalid labels was rejected because
   it inflates metrics. Prediction failures remain metric failures; invalid
   confirmed labels stop evaluation.
