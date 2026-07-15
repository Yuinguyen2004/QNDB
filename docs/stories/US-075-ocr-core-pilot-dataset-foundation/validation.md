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
| Unit | Strict text normalization, formula rejection, explicit reviewed STT join and inferred-join rejection, mapping/exclusion validation, hash dedupe, person/STT grouping, conflict-reconciliation states, opaque ids, deterministic selection, train-only pins, 120/30/50 counts, deterministic 24/6 non-conflict sample, row reconciliation, mismatch/CER accounting, seal/sample digest tamper, overwrite/path refusal |
| Integration | Read-only official Sheet-1 join, workbook-versus-approved-ledger truth precedence, seal binding and invalidation, before/after workbook hash, local candidate and exclusion ledgers, sample selection before label/prediction access, separate partition workbooks, preview rejection, exact aggregate metrics |
| E2E | Candidate -> insufficient-cohort refusal or preview -> exact-200 seal -> deterministic 50/24/6 secondary sample -> three review workbooks -> primary/required two-layer review -> evaluation |
| Platform | BitLocker/LUKS destination-workspace proof before writes, no unencrypted temp/copy, controlled read-only original-source checks, owner-private atomic output, and LibreOffice openability without repair or password prompts |
| Performance | Downstream only: fresh CPU-only per-OS 50-case timing with no warmup discard, monotonic E2E first-load-inclusive durations and nearest-rank p95 item 48; whole-run <=100 ms process-tree memory samples and exact 4,000,000,000-byte cap; canonical byte parity with timing/RAM/OS evidence separate. US-075 records aggregate current-corpus candidate/workbook runtime only |
| Retention | Recorded supersession clock, 90-day expiry, scoped logical deletion, aggregate tombstone, distinct verifier inventory/readback, zero temp/backup residue, partial-purge refusal |
| Holdout custody | Coordinator primary reviewer/sole ACL owner, distinct time-bounded secondary reviewer, no technical/tuning row access, frozen per-OS bundle manifest, one atomic cross-OS blinded event, aggregate-only return, compromise retirement |
| Active learning | One optional round, exact 50 crop examples, group-disjoint sources, active_train manifest/digest, primary review, one distinct secondary reviewer for all 50 crops, train-only containment, no holdout reuse |
| Fine-tune trigger | All-dev-gates candidate set, identical-manifest-digest dedupe, fixed pre-holdout lexicographic ranking by citizen_id/birth_date/full_name exact match then aggregate CER/total uncompressed logical manifest bytes/signed archive bytes/CPU p95/manifest digest, one frozen candidate, no holdout-based selection, complete 30-case dev thresholds, deterministic per-field maximum-coverage-at-100%-precision status thresholds with 24/24/21 dev Rõ floors, change invalidation, baseline-pass skip, dev-mismatch taxonomy |
| Logs/Audit | Stdout/stderr privacy scan, no raw paths/values, ignored-root containment, `git check-ignore` proof, and tracked diff scan |

## Fixtures

- Synthetic ignored roots with at least 221 real-shaped person groups, 16
  fully reconciled train-only pins, one byte-identical duplicate, different-byte scans sharing
  one STT, one reviewed layout exclusion, and no real PII.
- Synthetic official workbook, mappings, predictions, labels, formula cells,
  path escapes, row tampering, reviewer metadata, and seed changes created by
  `--self-test`.
- Synthetic mappings cover missing, ambiguous, unmatched, filename/ordinal,
  OCR-derived, fuzzy, and name-derived STT/truth joins; every inferred join is
  rejected.
- Synthetic reconciliation states cover two independent scan reads,
  official-record-owner confirmation, incomplete confirmation, and unresolved
  disagreement, plus every pairwise role collision and owner-as-reviewer case.
- Synthetic sealed ids cover exact 24/120 train and 6/30 dev selection while
  excluding conflict and already double-reviewed cases, deterministic reruns,
  algorithm/seed changes, and missing/extra/moved/tampered sample rows.
- Missing and field-invalid predictions plus invalid confirmed labels, so the
  metric and fail-closed rules are executable.
- Ignored current OCR run and official workbook for aggregate-only preview and
  immutability proof. Current real values and paths are never copied into
  commands, tracked files, or logs.

## Commands

```text
python3 -m py_compile tools/ocr-paddle/controlled_original_preflight.py tools/ocr-paddle/workspace_preflight.py tools/ocr-paddle/review_benchmark.py tools/ocr-paddle/prepare_dataset.py tools/ocr-paddle/baseline_recognize.py
python3 tools/ocr-paddle/controlled_original_preflight.py
python3 tools/ocr-paddle/workspace_preflight.py
python3 tools/ocr-paddle/review_benchmark.py --self-test
python3 tools/ocr-paddle/prepare_dataset.py --self-test
.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py --self-test
git diff --check
```

Current-corpus, LibreOffice, privacy, and `git check-ignore` commands run only
against opaque local paths. Record their aggregate result and exit status, not
the private command arguments or row values.

`.ocr-paddle-venv` currently lacks `openpyxl`; the review self-test passed with
system `python3` and `openpyxl` `3.1.5`. This does not weaken any gate.

## Acceptance Gates

### Input And Privacy

- [ ] Every generated PII artifact and mutable PII input resolves inside the
  approved ignored local root; every generated artifact passes
  `git check-ignore`.
- [ ] Source paths resolve inside the approved source root, and path traversal
  or symlink escape fails.
- [ ] Output is owner-private, temporary output stays in the destination root,
  successful writes are atomic, and existing files are not overwritten.
- [ ] Before any write, the project-controlled mutable OCR workspace destination
  proves BitLocker protection on Windows or LUKS protection on Ubuntu/Linux.
  Every copied scan/page/crop/temp, mutable map/label/prediction,
  reconciliation/review XLSX, candidate ledger, seal/manifest, training
  data/checkpoint, and output/bundle stays within it; no unencrypted temp/copy is
  created.
- [ ] Original authoritative record-system scans and the official workbook may
  remain outside the encrypted workspace without relocation or
  source-volume-encryption evidence. They have explicit approved paths,
  least-privilege read-only access, path/symlink containment, applicable
  signature/type validation, before/after workbook and source-inventory SHA-256,
  and no-write proof.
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
- [ ] The official workbook is not required to reside on the workspace-encrypted
  volume when it remains in approved controlled read-only storage; its access
  controls, containment, validation, before/after SHA-256, and no-write proof
  still fail closed.
- [ ] Protected workbook values are text cells, leading zeroes survive a
  round-trip, formula cells are rejected, and formula-like text is not executed.
- [ ] Train, dev, holdout, and preview workbooks each open in LibreOffice without
  repair, warning, or formula prompt and preserve their partition metadata.
- [ ] No custom file encryption or password-protected XLSX is introduced;
  LibreOffice opens the artifacts directly while the underlying volume supplies
  encryption at rest.

### Cohort And Seal

- [ ] Additional real QNDB scans use the same supported layout and are supplied
  by the official-record owner/coordinator; tracked evidence records aggregate
  acquisition counts only and no PII.
- [ ] Every person group has one explicit reviewed STT mapping and a matching
  authoritative official-workbook row. Filename text, file ordinal, OCR
  output, fuzzy matching, and name matching cannot infer STT or truth; missing,
  ambiguous, unmatched, and inferred joins fail closed.
- [ ] For every explicit STT, approved reconciliation-ledger truth is used only
  when workbook CCCD is blank, invalid, or conflicts; otherwise valid matching
  official-workbook truth is used. No inference or guessing is accepted.
- [ ] Every ledger override has a complete approved resolution with normalized
  `scan_reader_1`, `scan_reader_2`, and `official_record_owner` pairwise
  distinct and confirmed out of band. Unresolved cases are excluded; a group is
  eligible only with valid workbook truth or approved ledger truth.
- [ ] The ledger is authoritative only for OCR dataset/evaluation and never
  mutates or replaces the official business record. It records reason category,
  workbook snapshot digest, ledger version, approval state/time, and opaque
  case/STT reference while raw values remain private.
- [ ] Ledger SHA-256 is computed over canonical ledger payload excluding every
  digest field and is stored once in the companion manifest/seal; resolution
  rows do not contain their enclosing ledger digest.
- [ ] The dataset seal binds source-inventory digest, workbook digest, ledger
  version/digest, and precedence algorithm. Source inventory covers source byte
  hashes, explicit STT mappings, layout dispositions, and dedupe/group
  membership.
- [ ] Any source bytes, mapping, layout, grouping, workbook, ledger, or
  resolution change invalidates candidates, sample, seal, reviews, and metrics
  and requires regeneration and reapproval.
- [ ] Sealing fails with fewer than 220 eligible real person groups remaining
  after hash dedupe, person/STT grouping, layout rejection, reconciliation,
  encryption, and path gates; the threshold is never reduced to 200.
- [ ] With at least 220 eligible groups, fixed inputs/seed select exactly 200
  and rerun to the same membership, opaque ids, row order, assignments, and
  seal digest.
- [ ] Surplus eligible groups are acquisition buffer only: they appear in no
  partition, holdout, or metric denominator.
- [ ] The exact assignment is 120 train, 30 dev, and 50 holdout person groups.
- [ ] Before complete approved resolution, neither scan nor workbook truth is
  chosen through guessing or inference.
- [ ] Every reconciled conflict has two independent scan reads and confirmation
  by the person responsible for the authoritative official record.
- [ ] Normalized `scan_reader_1`, `scan_reader_2`, and
  `official_record_owner` identities are pairwise distinct; collision or a
  missing role fails closed and makes the case ineligible.
- [ ] Outcomes exist only in the local/private/git-ignored ledger; the official
  workbook remains byte-identical.
- [ ] Incomplete or disputed groups are absent from eligibility and all
  partitions; unresolved disagreement fails closed.
- [ ] Every reconciled conflict selected into the cohort is present exactly
  once and train-only.
- [ ] Byte-identical scans deduplicate, all different-byte scans sharing an STT
  stay in one group, and no hash/person/STT appears across partitions.
- [ ] Mapping ambiguity, unreviewed layout omission, candidate or seed tamper,
  or split mutation invalidates the seal.
- [ ] Before any label or prediction content is opened, sealed case ids and
  partition deterministically select all 50 holdout cases, exactly 24 of 120
  non-conflict train cases, and exactly 6 of 30 non-conflict dev cases.
- [ ] Conflict and already double-reviewed cases are absent from the train/dev
  sampling pool and cannot replace or reduce the exact 24/6 sample.
- [ ] The sample persists its algorithm version, seed digest, ordered
  membership, and sample digest; identical inputs reproduce identical
  membership.

### Review Completion

- [ ] The sealed expected-case ledger reconciles exactly to each partition
  workbook: no missing, extra, duplicate, or moved rows; reviewed exclusions
  remain explicit ledger entries.
- [ ] Every confirmed label has a primary reviewer and valid timestamp.
- [ ] All three target labels (`citizen_id`, `birth_date`, and `full_name`) have
  a secondary reviewer and timestamp for all 50 holdout cases, exactly 24 of
  120 non-conflict train cases, and exactly 6 of 30 non-conflict dev cases;
  normalized primary/secondary identities differ.
- [ ] A missing, extra, duplicate, or moved sample row, sample membership or
  digest tamper, or normalized primary/secondary equality fails closed.
- [ ] For conflict cases, the two scan readers may fill primary/secondary roles,
  but the official-record owner fills neither.
- [ ] The reviewer coordinator confirms all distinct-human and role assignments
  out of band; workbook strings remain self-declared metadata, not authenticated
  identity proof.
- [ ] Any invalid confirmed CCCD, birth date, or full-name label fails the run.
- [ ] At least 200 real CCCD labels are nonblank, valid, and human verified.
- [ ] US-075 remains incomplete until all three target labels have two-layer
  review for all required 50 holdout, 24-of-120 train, and 6-of-30 dev cases.

### Holdout Custody And Evaluation

This is an overall model/release gate and dataset-access contract; executable
support and proof are pending.

- [ ] The data coordinator is sole holdout custodian and ACL owner. Holdout
  inputs/crops, row-level truth, predictions, review workbooks, and evaluation
  outputs remain in a separate BitLocker/LUKS workspace area. The
  coordinator is primary reviewer for all three labels.
- [ ] Only the custodian and a time-bounded designated secondary reviewer for
  review can access that area; this distinct human performs secondary review of
  all three labels. Export/copy is forbidden. Technical/model owners and tuning
  operators have no row-level holdout or diagnostic access before or after
  evaluation.
- [ ] The technical owner submits a frozen manifest binding per-OS bundle
  digests. Exactly one atomic blinded event runs it once on Ubuntu 24.04 and once
  on Windows 11 against identical sealed inputs, compares parity, then computes
  aggregate metrics/pass-fail once.
- [ ] The review-only pilot holdout decision uses exactly 50 cases and passes
  only with `citizen_id` exact at least `49/50`, `birth_date` exact at least
  `48/50`, canonical-normalized `full_name` exact at least `45/50`, zero
  processing/path failures, and exact row reconciliation with no missing row.
- [ ] Missing or invalid field predictions remain mismatches and are never
  dropped. Aggregate CER is reported but is not an additional pass gate. A pass
  permits no automatic personnel write; human review remains mandatory. This
  downstream gate does not determine US-075 completion.
- [ ] The same blinded aggregate event requires 100% precision among outputs
  marked `Rõ` for each target field under the existing exact-match rule,
  including canonical normalization for `full_name`. One false `Rõ` fails the
  gate and retires all 50 holdout cases.
- [ ] On exactly 50 holdout cases, `Rõ` coverage is at least `40/50`
  `citizen_id`, `40/50` `birth_date`, and `35/50` canonical-normalized
  `full_name`. Correct outputs marked `Cần kiểm tra` do not count toward `Rõ`
  coverage. Only aggregate per-field counts, precision, coverage, and pass/fail
  leave the holdout area. This downstream utility gate does not determine
  US-075 completion.
- [ ] No retry, rerun, partial re-evaluation, per-OS tuning feedback, or third
  execution occurs. A completed metric-gate failure, interruption,
  bundle/digest change, unauthorized access, ACL breach, copy, per-row
  disclosure, repeated evaluation, diagnostic feedback, or other compromise
  retires all 50 cases.
- [ ] Retired cases never enter train or `active_train`, and no row-level
  diagnostics/error analysis is performed or released from them in this goal/
  release cycle.
- [ ] A replacement cycle starts only after explicit user approval and seals 50
  fresh real cases group-disjoint from every current or historical train, dev,
  `active_train`, and holdout group. Access/evaluation evidence is aggregate-only
  and contains no identities or private paths.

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

### Retention And Verified Purge

- [ ] The data coordinator owns retention/purge, and recorded `superseded_at`
  starts the 90-day clock for each dataset seal or model version.
- [ ] Purge covers only project-controlled OCR working copies/artifacts and
  superseded bundles: rendered pages/temp crops, candidates, workspace mappings,
  reconciliation/review XLSX, labels, predictions, seal/private manifests, and
  obsolete addon/model bundles when applicable. Authoritative record-system
  scans and the official workbook are never deleted.
- [ ] Tombstones retain only supersession/purge timestamps, artifact-category
  counts, pre-purge aggregate digest(s), and verifier approval; they contain no
  values, reviewer identities, filenames, or private paths.
- [ ] A second distinct human verifies post-purge inventory/readback finds zero
  in-scope artifacts and no temporary or backup residue.
- [ ] BitLocker/LUKS SSD proof records logical deletion plus absence/readback
  inventory and makes no physical-overwrite or secure-erase claim.
- [ ] Current plus at most one prior bundle exists only within the 90-day
  window; the prior expires at day 90. Failed/partial purge fails closed and
  blocks release and next data reuse.
- [ ] Model/app bundle purge is treated as a downstream pilot gate, not a US-075
  completion gate.

## Downstream Canonical Exact-Match Gate

This is a downstream model-evaluation contract, not a US-075 completion gate;
executable proof is pending.

- [ ] The same frozen, versioned field canonicalizer is applied separately to
  every confirmed label and prediction before any exact-match metric.
- [ ] `citizen_id` is valid only as exactly 12 ASCII digits; leading zeroes are
  preserved, and spaces, separators, or automatic correction are rejected.
- [ ] `birth_date` is a valid Gregorian date serialized exactly as `dd/MM/yyyy`
  with leading zeroes.
- [ ] `full_name` is normalized to Unicode NFC, trimmed, all whitespace runs are
  collapsed to one ASCII space, and text is uppercased while Vietnamese
  diacritics, hyphens, and token order are preserved.
- [ ] Accent stripping, fuzzy matching, and spelling correction are forbidden.
- [ ] Exact match compares canonical outputs. An invalid confirmed label fails
  evaluation; an invalid prediction remains a mismatch.

## Downstream Active-Learning Gate

This is not a US-075 completion gate; implementation and proof are pending.

- [ ] Only after the fine-tuning path is triggered and its initial dev evaluation,
  exactly one optional round creates
  exactly 50 verified crop examples, each `citizen_id` or `birth_date`.
- [ ] Sources are new/surplus real person groups group-disjoint from every
  sealed 200 group and all prior partitions/holdouts. Multiple fields may share
  one active group, but total crops equal 50 and no active group overlaps a
  sealed group.
- [ ] The auxiliary `active_train` manifest records source hash, STT, group id,
  field, crop digest, label-review metadata, selection algorithm/version/seed,
  and `active_train` digest; tamper fails closed.
- [ ] Every crop has primary review. One independent secondary reviewer,
  distinct from the primary after normalized identity checks, reviews all
  exactly 50 crops and their field/label assignments. Missing review, equal
  normalized reviewer identity, or review failure blocks execution and fails
  closed.
- [ ] Active data may train only and never enters dev, holdout, baseline
  comparison, or release metrics. It does not change the 220-to-200 selection or
  120/30/50 seal. No current, old, or retired holdout input/truth/prediction may
  enter `active_train`.
- [ ] Overlap, crop count other than 50, invalid label, missing required review,
  tamper, or a second round without a new user-approved release cycle fails
  closed.

## Downstream Fine-Tune Trigger

This is not a US-075 completion gate; implementation and proof are pending.

- [ ] Model/runtime/configuration/deterministic-preprocessing digests are frozen,
  and the exact candidate runs on all 30 dev cases before holdout access.
- [ ] Exactly one deterministic frozen candidate receives holdout authorization
  only after `citizen_id` exact `30/30`, `birth_date` exact at least `29/30`,
  canonical-normalized `full_name` exact at least `27/30`, zero missing or
  invalid predictions, and zero processing failures.
- [ ] Before holdout access, every candidate passing all dev gates is ranked by
  the fixed lexicographic order after candidates with identical SHA-256 manifest
  digests are deduplicated: higher `citizen_id` exact match, higher `birth_date`
  exact match, higher canonical-normalized `full_name` exact match, lower
  aggregate CER, smaller total uncompressed logical manifest bytes, smaller
  signed archive bytes, lower CPU p95, then the lexicographically smaller SHA-256
  manifest digest. Both size values meet their independent
  `1,500,000,000`-byte gates.
- [ ] The unique selected candidate, manifest digest, and manifest are frozen before holdout.
  Holdout results evaluate only that candidate and never select, rank, tune, or
  replace a model. Metric definitions, any upstream weights, and ordering are
  frozen before holdout and do not change after holdout results. A selected
  baseline skips fine-tuning.
- [ ] A failed baseline receives row-level dev-mismatch classification without
  holdout access. Invalid crop/layout/preprocessing cases are fixed through
  versioned deterministic preprocessing and force a full frozen-baseline rerun.
- [ ] Training never conceals a preprocessing defect. Fine-tuning uses only
  recognition errors on valid crops. Any model, runtime, configuration, or
  preprocessing change invalidates prior dev predictions/metrics and holdout
  authorization, binds new digests, and returns the candidate to the full dev
  gate; no other candidate inherits authorization.

## Downstream Field Review-Status Gate

This is a downstream model/UI gate, not a US-075 completion gate;
implementation and proof are pending.

- [ ] Every OCR field defaults to `Cần kiểm tra`.
- [ ] A field is `Rõ` only when its layout is supported, its crop is valid, its
  field format is valid, and confidence meets that field's threshold.
- [ ] Each field-specific threshold is calibrated only on dev by maximizing
  `Rõ` coverage subject to 100% precision for predictions marked `Rõ`; when
  multiple thresholds produce the same maximum coverage, the higher threshold
  is selected.
- [ ] Before holdout, the selected thresholds produce dev `Rõ` coverage of at
  least `24/30` `citizen_id`, `24/30` `birth_date`, and `21/30` canonical-
  normalized `full_name`.
- [ ] Thresholds are frozen with the selected model, runtime, configuration,
  and preprocessing before holdout access.
- [ ] Unsupported layout, invalid crop or field format, confidence below the
  frozen threshold, and abstention remain `Cần kiểm tra`.
- [ ] No manual override can promote a field to `Rõ`.
- [ ] The app always displays `citizen_id`, `birth_date`, and `full_name`.
- [ ] Before row commit, every field still marked `Cần kiểm tra` has a separate
  explicit user confirmation.
- [ ] All fields still marked `Rõ` may be accepted with one row-level
  confirmation.
- [ ] Any user edit clears that field's OCR status and confidence, sets
  provenance to `user-edited`, and requires explicit reconfirmation before
  commit.
- [ ] OCR output is never written automatically to personnel.

## Downstream Supported-Layout Fingerprint Gate

This is a downstream pipeline gate, not a US-075 completion gate;
implementation and proof are pending.

- [ ] Approved supported-layout fingerprints form a versioned frozen allowlist.
- [ ] An allowed fingerprint match requires A4 portrait within 3% aspect-ratio
  tolerance and automatic rotation only in multiples of 90 degrees.
- [ ] Residual skew after deskew is at most 3 degrees.
- [ ] Every required landmark's horizontal and vertical offsets from its
  fingerprint position are at most 3% of page width and height, respectively.
- [ ] A3, stitched, missing-landmark, and unknown layouts are rejected and
  require a rescan.
- [ ] No force override exists; each new layout requires a separately validated
  and released fingerprint before allowlist admission.

## Downstream Signed Package Lifecycle Gate

This is not a US-075 completion gate; implementation and proof are pending.

- [ ] One canonical all-file manifest enumerates every logical file by normalized
  relative path, byte length, SHA-256 digest, role, and compatibility
  declaration.
- [ ] A detached RSA-PSS/SHA-256 signature covers the canonical manifest; the app
  pins the trusted public key and `key_id`, while the private key remains offline.
- [ ] Unsigned or invalid signatures, unknown `key_id`, duplicate or unsafe paths,
  extra or missing files, and byte-length or digest mismatches fail closed.
- [ ] Only offline signed import is accepted. The candidate is verified in
  staging for signature, complete contents, compatibility, and size, runs its
  packaged self-test, and becomes active only through an atomic switch after all
  checks pass.
- [ ] At most the current package and one signed compatible prior exist within
  retention. Only the technical owner may perform an audited rollback to that
  prior, and rollback cannot bypass or revive invalid approvals.
- [ ] The signed archive is no larger than `1,500,000,000` bytes.
- [ ] Independently, the sum of all uncompressed logical manifest files is no
  larger than `1,500,000,000` bytes, including model, runtime, configuration,
  layout data, licenses, and metadata.
- [ ] No hidden first-run model download, installation, or cache warmup/population
  occurs; every required runtime byte is present as a manifest-listed file.

## Downstream Pilot Release/Deployment Gates

These are not US-075 completion gates.

- [ ] `LOQ` is recorded as the current Lenovo LOQ 15IRX9 working machine, not a
  hardware class or minimum customer specification.
- [ ] On that LOQ, CPU-only Ubuntu 24.04 and Windows 11 predictions are identical
  from the same sealed/canonical benchmark inputs; canonical model,
  configuration, supported-layout fingerprint, and canonicalizer identities
  match. The OS-specific `win-x64` and `linux-x64` runtime/RID bundles each have
  their own signed digest, both digests are bound into one release manifest, and
  runtime binary digests need not be identical.
- [ ] Each OS benchmark starts one fresh CPU-only process and processes the same
  canonical ordered 50 cases with no warmup run or discarded warmup case.
- [ ] A monotonic E2E timer starts before each case's input read/render and ends
  after normalized values, confidence, status, and the complete structured
  result. The first case includes first model load; human UI/review time is
  excluded. Sorting all 50 durations ascending, p95 is nearest-rank item 48.
  Failed, missing, or incompletely timed cases remain failures and are not
  dropped, replaced, or retried.
- [ ] Memory is sampled for the whole run no more than 100 ms apart. Each sample
  sums main-process and all-descendant resident-set bytes on Ubuntu or working-
  set bytes on Windows; peak is the maximum sum. The cap is exactly
  `4,000,000,000` bytes and peak must not exceed it. External OS page cache is
  excluded. Crash, a missing
  descendant, or incomplete telemetry fails.
- [ ] Canonical Ubuntu and Windows result bytes match byte-for-byte for case
  order, field order, normalized values, status, confidence integer `0..10000`,
  layout, abstention, error codes, and aggregate metrics. Timing, RAM, and
  hardware/OS/power-mode fingerprints are separate evidence.
- [ ] Each LOQ OS run has p95 at or below 5 seconds per page, zero processing/
  path failures, and an aggregate hardware/OS/power-mode fingerprint.
- [ ] Every actual customer machine separately passes fully offline E2E on its
  real OS/hardware under the same fresh-process timing, exact-byte RAM,
  telemetry, and zero-failure protocol, with p95 at or below 5 seconds/page.
- [ ] LOQ proof never substitutes for customer-machine acceptance; customer
  proof never redefines LOQ parity; the addon satisfies both independent
  `1,500,000,000`-byte package limits; all existing data/security gates still
  pass.
- [ ] The CPU-only pilot ships `win-x64` and `linux-x64` RID bundles.
- [ ] ARM64 is added only for an actual customer need as a separate RID bundle
  that passes the full validation and that customer's acceptance.
- [ ] Every redistributed dependency uses MIT, BSD-2-Clause, BSD-3-Clause,
  Apache-2.0, ISC, Python-2.0, or CC0, or a model uses a verified commercial
  license that permits offline redistribution.
- [ ] Unknown, research-only, noncommercial, GPL, AGPL, SSPL, and licenses with
  unapproved obligations are blocked.
- [ ] A signed release manifest binds the complete SBOM, license texts, required
  notices, and shipped bundle digests; runtime downloads never occur.
- [ ] Three normalized, out-of-band-confirmed humans are pairwise distinct: the
  data coordinator approves dataset/review/reconciliation/retention-purge; the
  technical owner approves model metrics, security, offline operation, addon
  integrity, LOQ parity, and every customer-machine gate; the final user/product
  owner approves automated UI results and UAT.
- [ ] The reusable release manifest binds the dataset seal, model, runtime,
  configuration, addon, app build, supported-layout fingerprints, each RID
  bundle with its signed digest, and signed SBOM/license evidence.
- [ ] A separate per-customer deployment manifest references the release digest
  and binds customer-machine evidence, acceptance, and approval.
- [ ] A new customer receives separate deployment acceptance and approval
  without changing the release when bound digests and configuration are
  unchanged. Any change to a bound dataset seal, model, runtime, configuration,
  addon, app build, supported-layout fingerprint, RID-bundle identity/digest, or
  SBOM/license evidence invalidates the relevant approval and creates a new
  release.
- [ ] Missing, expired, revoked, rejected, role-colliding, or unbound approval
  blocks its release or deployment. Approval evidence contains only role,
  status, timestamp, and manifest digest, with no PII or private paths.
- [ ] For each customer machine, the technical owner approves installation,
  bundle digest, fully offline E2E, p95, RAM, path, and security evidence.
- [ ] The final user/product owner approves UAT on that exact customer machine.
- [ ] An unchanged deployment inherits data-coordinator approval only through
  the bound release and dataset digests.
- [ ] Any change to that release-bound set creates a new release requiring fresh
  approvals from all three release roles.

## Acceptance Evidence

Ledger authority and invalidation implementation proof completed on 2026-07-13:

- Candidate and preview commands now require a mode-`0600` private ledger with
  an exact schema. Approved rows require valid matching scan-reader values,
  owner-confirmed/resolved CCCD, normalized pairwise-distinct role strings,
  current workbook snapshot SHA-256, UTC approval time, and the procedural out-
  of-band confirmation marker. `INCOMPLETE` and `DISPUTED` never supply truth.
- Manifest labels no longer supply dataset truth or train-only pins. Valid
  workbook CCCD wins without a resolution; blank/invalid workbook CCCD may use
  only matching approved ledger reasons; a differing approved `conflict`
  resolution supplies truth and is the only train-only pin source. Unresolved
  groups remain ineligible.
- Ledger SHA-256 uses canonical sorted JSON payload excluding digest/SHA fields.
  Source inventory canonically binds source bytes, every explicit mapping and
  layout disposition, plus dedupe/person-group membership. Candidate rows and
  preview metadata bind source inventory, workbook, ledger version/digest, and
  precedence; the existing full candidate digest then invalidates old splits
  and review metadata.
- Synthetic tests cover blank/conflict precedence, unresolved exclusion, stale
  workbook, invalid reason/value, normalized role collision, formula-leading
  metadata, mixed versions, ledger payload change, source-layout change,
  provenance tamper, excessive conflict pins, and stale split rejection.
- This is procedural integrity/invalidation proof, not authentication. No real
  resolution or governed source was used. Coordinator approval, ACL/audit
  evidence, the real 16-conflict ledger, and approved dataset-seal binding
  remain pending.

Controlled-original preflight implementation proof completed on 2026-07-13:

- Added one shared fail-closed source preflight for operator-selected PDF and
  XLSX roots that must match out-of-band approval. It rejects writable roots/
  files/directories, missing or non-
  regular files, path escape, any symlink component, duplicate inputs, invalid
  PDF header/trailer, and invalid or path-unsafe XLSX packages.
- The preflight opens originals read-only with no-follow semantics, records a
  deterministic relative-path/size/type/file-SHA-256 inventory plus stable file
  identity, retains the verified descriptors for Poppler/openpyxl, and verifies
  the complete inventory again before dataset or candidate/preview output
  publication. Path substitution cannot change the bytes consumed. Source
  changes on success or failure paths fail closed and staged output is removed.
- `prepare_dataset.py` uses its explicit `--input` as the approved PDF root.
  Candidate and preview commands now require `--official-root` in addition to
  the existing `--source-root`; the verified source hashes are reused for case
  grouping instead of reopening an unverified path.
- Python compilation and all OCR synthetic self-tests passed. The new source
  tests cover valid read-only PDF/XLSX inputs, write-capable sources, escape,
  leaf symlink, invalid type, byte mutation, inventory membership change, caller
  preflight refusal, parent-path substitution with retained-byte proof, and
  mutation-before-publish with no new final artifact.
- This is synthetic implementation proof only. No governed original was read.
  CLI roots select paths but do not authenticate coordinator approval. Approved-
  path binding, read-only ACL/audit no-write evidence on the governed Ubuntu and
  Windows source stores, actual LUKS/BitLocker success, and Windows private-
  permission evidence remain pending.

Encrypted-workspace enforcement proof completed on 2026-07-13:

- Added one shared fail-closed destination preflight before governed review,
  preparation, or prediction writes. Linux requires a LUKS1/LUKS2
  device-mapper UUID on every backing-device branch; plain or mixed dm-crypt,
  malformed/missing ancestry, and probe errors fail. Windows requires exactly
  one BitLocker volume with `FullyEncrypted` status and protection `On`.
- Prep uses one private hidden staging tree and atomically publishes a unique
  run only after success. Baseline and review multi-file commands stage every
  file, publish the set without overwrite, and remove call-created outputs on a
  later publish failure. Output symlinks/escapes fail; POSIX directories/files
  are `0700`/`0600`.
- Synthetic tests cover LUKS1/LUKS2, LVM and multi-parent backing graphs,
  mixed/plain rejection, BitLocker string/numeric forms, probe failures,
  caller-level no-artifact behavior, staging cleanup, symlink refusal, private
  modes, multi-file rollback, and path-free stdout/stderr.
- Python compile and all OCR synthetic self-tests passed. Three real CLI probes
  on the current plain-ext4 workspace failed closed with exit `2`, the generic
  message `workspace encryption proof failed`, no traceback/private path, and
  no output. The baseline privacy capture, ignore scan, `git diff --check`,
  `137/137` .NET regression tests, Harness verification/audit, and independent
  final review also passed.
- This is implementation and synthetic/fail-closed evidence only. No governed
  real data was processed. Actual Ubuntu LUKS and Windows BitLocker success
  proof, Windows private-permission evidence, and controlled read-only original-
  input preflight remain pending.

Tooling proof completed on 2026-07-11:

- `py_compile`, the synthetic self-test, independent fail-closed review, and
  `git diff --check` passed.
- The synthetic proof covers deterministic 120/30/50 assignment, 16 synthetic
  fully reconciled train-only pins, split-swap rejection, path and symlink containment, formula
  safety, private output, two-reviewer holdout checks, exact row reconciliation,
  invalid-label failure, and invalid-prediction CER.
- The official workbook streamed read-only with 299 unique STTs and 156 valid
  12-digit CCCDs. Its SHA-256 remained
  `c61e1a32c5a955f1adeff0c14c27c9e0d8de73c618801d52bbd6110183cebe31`.
- The local mapping inventory has 20 included units and one explicit A3 layout
  exclusion. Final candidate generation then stopped fail-closed: among the 16
  prior reviewed CCCD groups, eight disagree with valid official references
  and eight have blank or invalid official references. Each requires two
  independent scan reads and official-record-owner confirmation before it can
  become eligible. No v2 candidate, preview, split, or metric artifact was
  created from that conflict.
- The private root and generated files are mode `0700` and `0600`; git-ignore,
  path/symlink, aggregate stdout/stderr privacy, and no-partial-output checks
  passed.
- LibreOffice round-tripped the non-evaluable preview with no stderr or repair,
  and the repository regression suite passed `137/137`.
- The final Codex Security working-tree diff scan covered the OCR review tool
  and produced zero reportable findings. Formula-leading CSV values are now
  neutralized before persistence; reviewer strings are explicitly procedural,
  self-declared metadata with out-of-band human confirmation.

Real approved-ledger reconciliation and authenticated dataset-seal binding,
governed source-store ACL/path proof, actual cross-platform encrypted-workspace
success proof, holdout
custody/ACL enforcement, blinded one-shot evaluation, compromise retirement,
active-learning implementation, and their synthetic self-test cases are pending.
The current `story verify US-075` pass does not prove these contract
requirements, and real governed runs must not proceed until they are implemented.
Downstream frozen-candidate dev-to-holdout authorization, identical-manifest-
digest deduplication, deterministic pre-holdout ranking and manifest-digest
tie-break, one-candidate freeze, deterministic dev status-threshold calibration
and coverage floors, no-holdout-selection, and mismatch-classification proof are
likewise pending and do not determine US-075 completion.
Downstream app-review display, per-field/row confirmation, edit-provenance
reset, reconfirmation, and no-automatic-write proof are also pending and do not
determine US-075 completion.
Downstream signed-package trust, staged activation, rollback, exact dual-size,
and no-hidden-first-run proof are also pending and do not determine US-075
completion.
Downstream canonical exact-match implementation and executable proof are also
pending and do not determine US-075 completion.

Pending private-ledger reconciliation of the 16 conflicts, at least 220
eligible real person groups, primary review of all sealed labels, and distinct
secondary review of all three labels for the required 50 holdout, 24
non-conflict train, and 6 non-conflict dev cases, plus BitLocker Windows and LUKS
Ubuntu/Linux destination-workspace proof before writes and controlled read-only
original-source proof. The story cannot be marked complete from synthetic proof
or the earlier non-evaluable preview.
