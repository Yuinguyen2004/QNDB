# Todo

## Current Slice: Project Pause Checkpoint

- [x] Review the current Git diff and confirm local/private OCR artifacts remain excluded.
- [x] Commit the complete tracked project state on the current branch.
- [x] Push the checkpoint branch and verify the remote commit matches locally.

Review:

- Checkpoint scope is 36 modified tracked files plus four intended new project
  files; ignored databases, backups, OCR datasets, models, and Harness state
  remain outside Git.
- Fresh validation passed: `git diff --check`, all OCR Python compilation and
  synthetic self-tests, and `dotnet test ReserveForce.sln` at 137/137.
- Checkpoint branch: `codex/ocr-core-pilot`; push establishes its first
  upstream at `origin/codex/ocr-core-pilot`.

## Current Slice: OCR Ledger Authority And Source-Inventory Binding

- [x] Inspect the accepted ledger precedence, reviewer identity, canonical digest, and invalidation contract against the current candidate/split flow.
- [x] Replace prior-label truth and train-only inference with a required private approved reconciliation ledger for blank/invalid/conflicting workbook CCCD cases.
- [x] Compute canonical ledger and source-inventory SHA-256 values and bind them with workbook digest, ledger version, and precedence algorithm into every candidate row.
- [x] Make candidate/split loading fail closed on missing, inconsistent, stale, or tampered bindings; keep unresolved groups ineligible.
- [x] Extend synthetic self-tests for valid precedence, incomplete approval, role collisions, workbook mismatch, ledger/source mutation, and old split invalidation.
- [x] Update US-075 status/evidence without claiming governed approval, reconciliation completion, cohort readiness, training, holdout, or app integration.
- [x] Run Python, Harness, privacy, diff, regression, and independent security-sensitive validation.

Review:

- `review_benchmark.py` now requires a private ledger for candidate/preview
  generation, applies workbook-or-approved-ledger precedence, rejects
  incomplete/disputed/role-colliding/stale resolutions, and derives train-only
  status only from approved workbook conflicts.
- Canonical ledger and source-inventory SHA-256 values are bound with the
  workbook digest, ledger version, and precedence version in every candidate.
  Candidate loading requires one consistent provenance tuple; the full-row
  candidate digest invalidates stale splits and downstream review metadata.
- Synthetic coverage now proves approved blank/conflict resolution, unresolved
  exclusion, role/reason/version/workbook failures, ledger and mapping mutation,
  provenance tampering, excess train-only pins, and stale split rejection.
- Validation passed: Python compilation; controlled-original, workspace,
  review, preparation, and PaddleOCR baseline self-tests; `story verify US-075`;
  Harness audit `0/100`; privacy/path/git-ignore scans; `git diff --check`; and
  the full .NET suite at `137/137`. The baseline test must use the documented
  `.ocr-paddle-venv`; system Python lacks `paddleocr`.
- Independent final security review found no remaining P1/P2 issue. Ledger
  SHA-256 remains integrity/invalidation evidence rather than authenticated
  approval, and Windows private-permission proof remains an external gate.
- No governed real data was read or written. Real 16-case reconciliation,
  authenticated coordinator approval and dataset-seal binding, positive
  LUKS/BitLocker and source ACL evidence, cohort/review/custody approval,
  training, release-model work, and app integration remain pending.


## Current Slice: Controlled-Original OCR Read-Only Preflight

- [x] Inspect the US-075 source-control contract and every governed OCR entry point; define the smallest fail-closed boundary.
- [x] Add one shared controlled-original preflight for approved-root containment, symlink/type validation, effective read-only access, stable SHA-256 inventory, and retained-descriptor/no-content-change proof.
- [x] Route the current governed dataset preparation path through the preflight without reading or writing governed real data.
- [x] Add synthetic self-tests covering success, mutation, symlink/path escape, invalid type/signature, write-capable sources, and parent-path substitution.
- [x] Update US-075 evidence and current-state handoff without weakening the remaining LUKS/BitLocker, reconciliation, cohort, review, and custody gates.
- [x] Run the smallest relevant Python, Harness, privacy, diff, and regression checks; independently review the security-sensitive diff.

Review:

- Added `controlled_original_preflight.py` with no-follow regular-file checks,
  effective read-only enforcement, PDF/XLSX validation, deterministic canonical
  SHA-256 inventory, stable identity, retained descriptors, and before-publish
  verification. CLI paths select roots but do not authenticate approval.
- `prepare_dataset.py` now feeds Poppler from the verified descriptor over
  stdin; candidate/preview generation requires `--official-root`, reuses the
  verified PDF hashes, and feeds openpyxl from the retained workbook descriptor.
- Synthetic tests cover source refusal, invalid signatures, escape/symlink,
  byte and membership mutation, parent-directory replacement, destination
  failure, staging cleanup, and publish ordering. No governed data was read.
- Validation passed: Python compilation, controlled-source/workspace/prep/
  review/baseline self-tests, updated `story verify US-075`, `git diff --check`,
  Harness audit, and `137/137` .NET tests. Independent final security review
  found no remaining P1/P2 issue after the descriptor-based TOCTOU fix.
- Actual governed root approval, ACL/audit no-write evidence, positive Ubuntu
  LUKS and Windows BitLocker/private-permission proof, ledger/invalidation,
  reconciliation, cohort/review/custody, training, and app integration remain
  pending.


## Current Slice: Project Documentation Current-State Refresh

- [x] Inventory tracked project documentation and separate living documents
  from historical specifications, decisions, and completed story evidence.
- [x] Add one canonical current-state document covering implemented product
  scope, architecture, validation, active OCR status, blockers, and next work.
- [x] Update root, architecture, product, proof-matrix, story-index, demo,
  Harness, and active-handoff documents to agree with that canonical state.
- [x] Mark the original specification and conceptual schema as historical input
  without rewriting their preserved requirements.
- [x] Run link/path, stale-claim, Markdown, Harness, Git diff, and regression
  checks; independently review the final documentation diff.

Review:

- Added `docs/PROJECT_STATUS.md` as the concise current-state authority and
  replaced inherited blank-project claims with the implemented .NET 8/Avalonia,
  SQLCipher, Excel, backup/restore, packaging, and validation state.
- Rewrote the architecture, proof snapshot, documentation/product/story
  indexes, scripts guide, and active OCR handoff. Historical spec/schema and
  upstream Harness maturity/component documents now identify their scope
  explicitly instead of masquerading as current product truth.
- Preserved all OCR security and governance gates: OCR remains lab-only at
  `0/16` CCCD exact match, no governed data run occurred, and real LUKS/
  BitLocker, controlled-original, ledger, cohort, review, custody, model, and
  app evidence remains pending.
- Validation passed: local links across all 35 changed Markdown files, targeted
  stale-claim scans, Harness matrix/backlog checks, `story verify US-075`, OCR
  Python compile/self-tests, `git diff --check`, and `137/137` .NET tests.
  Independent final review found no P1/P2 documentation issue.

## Current Slice: Encrypted OCR Workspace Preflight

- [x] Add one shared OS-native BitLocker/LUKS destination preflight with no new
  dependency and no write before proof succeeds.
- [x] Route every current governed dataset, review, and prediction write entry
  point through the shared preflight.
- [x] Require verified LUKS1/LUKS2 identity on every backing-device branch,
  rather than generic or mixed plain dm-crypt, and keep BitLocker
  `FullyEncrypted` plus protection `On`.
- [x] Prevent child-symlink output escape; make generated directories/files
  private `0700`/`0600`, atomic, and no-overwrite; publish multi-file command
  results as a rollback-safe set.
- [x] Extend synthetic checks to cover probes, caller-level fail-closed/no-
  artifact behavior, symlink refusal, private modes, and path-free logs.
- [x] Run Python compile/self-tests, US-075 verification, regression tests,
  privacy/ignore checks, and `git diff --check`; review the final diff before
  recording evidence.

Review:

- Added `workspace_preflight.py` with fail-closed native LUKS/BitLocker proof.
  Linux accepts only LUKS1/LUKS2 device-mapper UUIDs and requires every backing
  branch to be encrypted; Windows requires exactly one fully encrypted volume
  with protection on.
- Review, prep, and recognition now require an existing non-symlink encrypted
  root before writing. Prep publishes one private run atomically; baseline and
  review multi-file outputs stage, publish, and roll back as one set. Child
  symlinks, overwrites, partial output, and permissive modes fail closed.
- Validation passed: Python compile and all synthetic self-tests, three real
  ext4 fail-closed CLI probes with exit `2` and path-free output, baseline
  stdout/stderr privacy capture, ignore/privacy scans, `git diff --check`,
  `scripts/bin/harness-cli story verify US-075`, Harness audit, and `137/137`
  .NET regression tests. Independent final review found no P1/P2 issue.
- No governed data was read or written. Actual Ubuntu LUKS and Windows
  BitLocker success proof, Windows private-permission proof, and controlled
  original-source/workbook preflight remain pending.

## OCR Core Pilot Dataset Foundation

- [x] Lock the user-approved review-only validation architecture: local/ignored
  PII, read-only official workbook, person-group splits, exact cohort sizes,
  pinned train groups, separate human review, and fail-closed metrics.
- [x] Create the local OCR branch and checkpoint only the existing OCR work.
- [x] Add explicit STT joins, reviewed layout exclusions, source-hash dedupe,
  person/STT grouping, and opaque case ids.
- [x] Document the deterministic secondary-review contract: all 50 holdout
  cases plus exactly 24 of 120 non-conflict train and 6 of 30 non-conflict dev
  cases, with all three target labels reviewed and fail-closed sample integrity.
- [x] Document the downstream dev-to-holdout authorization for exactly one
  deterministic frozen candidate: complete 30-case thresholds of 30/30
  `citizen_id`, at least 29/30 `birth_date`, at least 27/30 canonical-normalized
  `full_name`, zero missing/invalid predictions or processing failures, and full
  dev reauthorization after any model/runtime/configuration/preprocessing
  change. This does not determine US-075 completion.
- [x] Document deterministic pre-holdout model selection among candidates that
  pass every dev gate: lexicographically prefer higher `citizen_id`, higher
  `birth_date`, higher canonical-normalized `full_name` exact match, lower
  aggregate CER, smaller total uncompressed logical manifest bytes, smaller
  signed archive bytes, lower CPU p95, then the lexicographically smallest
  SHA-256 manifest digest. Deduplicate identical manifest digests first; freeze
  one selected candidate and manifest; holdout results never select or replace a
  model; freeze metric definitions, upstream weights, and ordering before
  holdout. This does not determine US-075 completion.
- [x] Apply approved deterministic two-size ranking #38: after aggregate CER,
  prefer smaller total uncompressed logical manifest bytes, smaller signed
  archive bytes, lower CPU p95, then the approved lexicographically smallest
  SHA-256 manifest digest. Keep both size gates at `1,500,000,000` bytes and
  remove the prior ambiguous single-size wording.
- [x] Document the approved downstream review-only pilot holdout pass gate on
  exactly 50 cases: at least `49/50` `citizen_id`, `48/50` `birth_date`, and
  `45/50` canonical-normalized `full_name` exact matches; zero processing/path
  failures; exact row reconciliation with no missing row; missing/invalid field
  predictions retained as mismatches; aggregate CER reported but not duplicated
  as a pass gate; no automatic personnel write and mandatory human review. This
  does not determine US-075 completion.
- [x] Document the approved downstream field review-status policy: default every
  field to `Cần kiểm tra`; permit `Rõ` only for supported layout, valid crop and
  field format, and a field-specific confidence threshold calibrated only on
  dev at 100% precision. Freeze thresholds with the selected model/runtime/
  configuration/preprocessing before holdout; low confidence, abstention, or
  invalid/unsupported input stays `Cần kiểm tra`, and manual override cannot
  promote to `Rõ`. This model/UI gate does not determine US-075 completion.
- [x] Document the approved downstream app review policy consistently across the
  OCR contract: always display `citizen_id`, `birth_date`, and `full_name`;
  require a separate explicit confirmation for each `Cần kiểm tra` field before
  row commit; allow all `Rõ` fields to be accepted by one row-level confirmation;
  after any user edit clear that field's OCR status/confidence, mark provenance
  `user-edited`, and require reconfirmation; never write OCR output automatically
  to personnel. This UI gate does not determine US-075 completion.
- [x] Document the approved downstream supported-layout fingerprint gate as a
  versioned frozen allowlist with fail-closed geometry, rotation, skew, and
  landmark tolerances; reject A3, stitched, missing-landmark, and unknown
  layouts for rescan, with no force override or implicit new-layout admission.
  This downstream pipeline gate does not determine US-075 completion.
- [x] Document approved downstream package lifecycle decisions 25-27 across the
  OCR contract: canonical all-file manifest with detached RSA-PSS/SHA-256
  signature, pinned public key/`key_id`, offline private key, fail-closed package
  validation, offline signed import, compatibility/staging/self-test/atomic
  switch, audited technical-owner rollback only to the signed compatible prior,
  current plus one prior, exact dual `1,500,000,000`-byte limits, and no hidden
  first-run model download/install/cache warmup. This does not determine US-075
  completion.
- [x] Document downstream performance decision #28: one fresh CPU-only process
  per OS processes the ordered 50 cases with no discarded warmup; a monotonic
  E2E timer runs from input read/render, including first model load, through
  values/confidence/status/structured result. Human UI time is excluded; p95 is
  nearest-rank item 48, and any failed case remains a failure.
- [x] Document downstream RAM decision #29: cap peak memory at exactly
  `4,000,000,000` bytes, sample at intervals no longer than 100 ms for the full
  run, sum resident/working-set bytes for the main process and all descendants,
  exclude external OS page cache, and fail on crash or incomplete telemetry.
- [x] Document downstream parity decision #30: canonical Ubuntu/Windows outputs
  match byte-for-byte for case/field order, normalized values, status,
  confidence integer `0..10000`, layout, abstention, error codes, and aggregate
  metrics; timing, RAM, and OS fingerprints remain separate evidence. These
  downstream gates do not determine US-075 completion.
- [x] Document downstream platform, license, and release/deployment decisions
  #31-33: CPU-only `win-x64`/`linux-x64` pilot bundles; demand-driven separately
  validated ARM64; a fail-closed redistribution-license allowlist with signed
  SBOM/notices and no runtime downloads; and separate reusable release versus
  per-customer deployment manifests with explicit release invalidation rules.
  These downstream gates do not determine US-075 completion.
- [x] Document deployment approval roles decision #34: technical-owner evidence
  approval and exact-machine final UAT for each customer deployment; inherited
  data-coordinator approval only through unchanged bound release/dataset digests;
  and all three release-role approvals after any dataset/model/config/layout
  digest change creates a new release. This downstream gate does not determine
  US-075 completion.
- [x] Document the approved downstream blinded holdout utility gate: each target
  field has 100% precision among outputs marked `Rõ`; one false `Rõ` fails and
  retires the holdout; on exactly 50 cases `Rõ` coverage is at least `40/50`
  `citizen_id`, `40/50` `birth_date`, and `35/50` canonical-normalized
  `full_name`. Correct outputs marked `Cần kiểm tra` do not count toward `Rõ`
  coverage. This downstream gate does not determine US-075 completion.
- [x] Document canonical exact-match decision #35 across the OCR contract:
  strict 12-ASCII-digit `citizen_id`, canonical valid Gregorian `dd/MM/yyyy`
  `birth_date`, NFC/trim/collapsed-whitespace/uppercase `full_name` preserving
  Vietnamese diacritics, hyphens, and token order, no correction/fuzzy/accent
  stripping, and one versioned canonicalizer for labels and predictions before
  metrics. Invalid labels fail; invalid predictions remain mismatches. This
  downstream model-evaluation contract does not determine US-075 completion.
- [ ] Acquire additional real QNDB same-layout scans from the official-record
  owner/coordinator. Require every person group to have an explicit reviewed
  STT mapping and matching authoritative official-workbook row; filename
  text, file ordinal, OCR output, fuzzy matching, and name matching cannot infer
  STT or truth. Missing, ambiguous, or unmatched STT fails closed.
- [ ] Apply dataset-truth precedence per explicit STT: approved reconciliation-
  ledger truth when workbook CCCD is blank, invalid, or conflicts; otherwise
  valid matching official-workbook truth. Ledger overrides require complete
  approved resolutions with pairwise-distinct normalized roles confirmed out of
  band. Unresolved cases remain ineligible; the ledger never changes the
  official business record.
- [ ] Record reason category, workbook snapshot digest, ledger version, approval
  state/time, and opaque case/STT reference while raw values remain private.
  Compute ledger SHA-256 from canonical payload excluding any digest field and
  store it once in the companion manifest/seal, never in resolution rows.
- [ ] Bind the seal to a source-inventory digest covering source byte hashes,
  explicit STT mappings, layout dispositions, and dedupe/group membership, plus
  workbook digest, ledger version/digest, and precedence algorithm. Any source
  bytes/mapping/layout/grouping or workbook/ledger/resolution change invalidates
  candidates, sample, seal, reviews, and metrics and requires
  regeneration/reapproval.
- [ ] Implement executable ledger authority, canonical ledger/source-inventory
  digests, invalidation, actual BitLocker/LUKS success and governed source-store
  ACL/path proof, holdout
  custody/ACL enforcement, blinded one-shot accuracy/utility evaluation,
  compromise retirement, active-learning implementation, and synthetic
  self-test support. Until then, current story verification is not proof and
  governed runs must not proceed.
- [ ] Continue acquisition until at least 220 eligible real person groups remain
  after hash dedupe, person/STT grouping, layout rejection, reconciliation,
  encryption, and path gates; stop before seal below 220. Then
  deterministically select exactly 200, pin fully reconciled conflict groups to
  train, and seal 120 train/30 dev/50 holdout. Keep surplus groups out of
  partitions and metrics.
- [ ] Reconcile all 16 scan/workbook conflicts through two independent scan
  reads and confirmation by the person responsible for the official record;
  record outcomes only in a local/private/git-ignored ledger without changing
  the workbook.
- [ ] Enforce pairwise-distinct normalized identities for `scan_reader_1`,
  `scan_reader_2`, and `official_record_owner`. Allow the scan readers to serve
  as primary/secondary for the same case, but never the owner; role collisions
  or missing roles fail closed and keep the case ineligible.
- [x] Generate separate ignored train/dev/holdout review-workbook tooling and a
  non-evaluable current-corpus preview with strict text/formula safety.
- [ ] Enforce primary review on every label, distinct secondary review on every
  label for all 50 holdout cases and for exactly 24 of 120 non-conflict train
  cases plus 6 of 30 non-conflict dev cases. Each sampled case includes
  `citizen_id`, `birth_date`, and `full_name`; conflict or already
  double-reviewed cases are excluded from and cannot replace the 24/6 sample.
- [ ] Make the data coordinator sole holdout custodian and ACL owner. Keep
  holdout inputs/crops, row-level truth, predictions, review XLSX, mismatches,
  and error analysis in a separate BitLocker/LUKS workspace area accessible
  only to the custodian plus a time-bounded designated secondary reviewer; no
  export/copy. Coordinator performs primary review and the designated distinct
  human performs secondary review for all three labels.
- [ ] Deny technical/model owners and tuning operators row-level holdout and
  diagnostic access before and after evaluation. Accept a frozen manifest
  binding per-OS bundle digests. Coordinator runs one atomic blinded event: one
  Ubuntu 24.04 execution and one Windows 11 execution on identical sealed
  inputs, parity comparison, then one aggregate metric/pass-fail computation.
- [ ] Forbid retry, rerun, partial re-evaluation, per-OS tuning feedback, and a
  third execution. A completed metric-gate failure, interruption,
  bundle/digest change, unauthorized access, ACL breach, copy, per-row
  disclosure, repeated evaluation, diagnostic feedback, or other compromise
  retires all 50 cases. Never use retired cases in train/`active_train` or
  row-level diagnostics/error analysis in this goal/release cycle. Start a
  replacement cycle only after explicit user approval with 50 fresh real cases
  group-disjoint from every current or historical train, dev, `active_train`,
  and holdout group. Record aggregate evidence only, without identities/private
  paths.
- [ ] Downstream only: only after the fine-tuning path is triggered and its
  initial dev evaluation, allow exactly one
  optional active-learning round with exactly 50 verified `citizen_id` or
  `birth_date` crop examples from new/surplus real groups group-disjoint from
  every sealed 200 group and all prior partitions/holdouts.
- [ ] Create an auxiliary `active_train` manifest with source hash, STT, group
  id, field, crop digest, label-review metadata, selection algorithm/version/
  seed, and `active_train` digest. Multiple fields may share one active group,
  but total crops remain 50 and no active group overlaps a sealed group.
- [ ] Require primary review for all 50 crops. One independent secondary
  reviewer, distinct from the primary after normalized identity checks, reviews
  all exactly 50 crops and their field/label assignments. Missing review, equal
  normalized reviewer identity, or review failure blocks execution and fails
  closed.
- [ ] Use active data for training only, never dev/holdout/baseline comparison/
  release metrics, without changing 220-to-200 or 120/30/50. Forbid current,
  old, or retired holdout input/truth/prediction. Overlap, count !=50, invalid
  label, tamper, or a second round without a new user-approved release cycle
  fails closed.
- [ ] Downstream only: freeze model/runtime/configuration/preprocessing digests
  and run the exact candidate on all 30 dev cases. Authorize holdout for exactly
  one deterministic frozen candidate only after `citizen_id` exact `30/30`,
  `birth_date` exact at least `29/30`, canonical-normalized `full_name` exact at
  least `27/30`, zero missing/invalid predictions, and zero processing failures.
  Rank every candidate passing all dev gates before holdout by higher
  `citizen_id`, higher `birth_date`, higher canonical-normalized `full_name`
  exact match, lower aggregate CER, smaller total uncompressed logical manifest
  bytes, smaller signed archive bytes, lower CPU p95, then the lexicographically
  smallest SHA-256 manifest digest. Both size gates remain
  `1,500,000,000` bytes. Freeze one selected candidate and manifest; holdout
  results never select, rank, tune, or replace a model. Freeze metric
  definitions, upstream weights, and ordering before holdout and do not change
  them after holdout results. If the baseline is selected, skip training.
- [ ] If the frozen baseline fails, classify dev mismatches. Fix invalid crop,
  layout, or deterministic-preprocessing cases with a versioned/digested change,
  invalidate old dev results and holdout authorization, bind new digests, and
  rerun the full dev gate. Fine-tune only recognition errors on valid crops;
  never use training to hide preprocessing defects or access/reuse holdout data.
  Any model/runtime/configuration/preprocessing change returns to dev, and no
  other candidate inherits authorization. This is not a US-075 completion gate.
- [ ] Select the 24/6 train/dev secondary-review sample deterministically from
  sealed case ids and partition before labels or predictions are opened.
  Persist the versioned algorithm, seed digest, ordered membership, and sample
  digest; identical inputs must reproduce the same sample, and row drift,
  sample digest mismatch or tampering, or equal normalized primary/secondary
  reviewers must fail closed.
- [ ] Keep the 220-group intake buffer separate from the unchanged completion
  gate of at least 200 verified nonblank real CCCD labels in the sealed cohort.
- [x] Add exact-row aggregate evaluation where missing/invalid predictions are
  mismatches and contribute to CER, while invalid confirmed labels fail.
- [x] Verify atomic/private ignored-root output, official hash stability,
  deterministic reruns, LibreOffice openability, stdout/stderr privacy, and
  git-ignore containment.
- [x] Require BitLocker (Windows) or LUKS (Ubuntu/Linux) evidence before any
  write to the project-controlled mutable OCR workspace and every copied
  scan/page/crop/temp, mutable map/label/prediction, reconciliation/review XLSX,
  candidate ledger, seal/manifest, training data/checkpoint, and output/bundle
  written there. Fail closed and create no unencrypted temp/copy.
- [ ] Allow original authoritative record-system scans and the official workbook
  to remain in approved controlled read-only storage outside the encrypted
  workspace without relocation or source-volume-encryption evidence. Require
  least-privilege read-only access, path/symlink containment, applicable
  signature/type validation, before/after workbook and source-inventory SHA-256,
  and no-write proof.
- [ ] Prove both Windows BitLocker and Ubuntu/Linux LUKS mutable-workspace paths
  while preserving direct LibreOffice openability; do not add custom file
  encryption or password-protected XLSX.
- [ ] Record aggregate evidence only after every completion gate passes; do not
  use the current-corpus preview as model-readiness evidence. Acquisition
  evidence records aggregate counts only and no PII.
- [ ] Data coordinator: record `superseded_at` and purge project-controlled OCR
  working copies/artifacts within 90 days: rendered pages/temp crops, candidates,
  workspace mappings, reconciliation/review XLSX, labels, predictions, and
  seal/private manifests. Never delete authoritative record-system scans or the
  official workbook.
- [ ] Retain only aggregate non-PII tombstones with supersession/purge
  timestamps, artifact-category counts, pre-purge aggregate digest(s), and
  verifier approval. Require a second distinct human to verify zero in-scope
  artifacts and no temp/backup residue.
- [ ] Allow current plus at most one prior bundle only within the 90-day window;
  expire the prior at day 90. On BitLocker/LUKS SSDs prove logical deletion plus
  absence/readback inventory without claiming overwrite/secure erase. Any
  failed/partial purge blocks release and next data reuse.
- [ ] Downstream pilot gate, not US-075 completion: apply the same retention and
  verified-purge contract to obsolete addon/model bundles when applicable.
- [ ] Downstream only, not a US-075 completion gate: on the current Lenovo LOQ
  15IRX9, run one fresh CPU-only process per OS over the ordered 50 cases with no
  warmup discard. Time monotonically from input read/render through the complete
  structured result, include first model load, exclude human UI time, use p95
  nearest-rank item 48, and retain failures. Sample main-plus-descendant resident/
  working-set memory no more than 100 ms apart for the whole run; enforce peak
  <= `4,000,000,000` bytes and fail on crash/incomplete telemetry.
- [ ] Prove canonical Ubuntu 24.04/Windows 11 result bytes match byte-for-byte for
  case/field order, normalized values, status, confidence integer `0..10000`,
  layout, abstention, error codes, and aggregate metrics. Keep timing, RAM, and
  hardware/OS/power-mode fingerprints separate; each OS must still meet p95 <=5
  seconds/page and zero processing/path failures.
- [ ] Before deployment, separately prove every actual customer machine passes
  fully offline E2E on its real OS/hardware under the same timing, exact-byte
  RAM, telemetry, p95 <=5 seconds/page, and zero-failure protocol. LOQ proof
  cannot replace customer acceptance, customer proof cannot redefine LOQ parity,
  and the addon must satisfy both independent `1,500,000,000`-byte limits.
- [ ] Ship the CPU-only pilot as `win-x64` and `linux-x64` RID bundles. Add
  ARM64 only for an actual customer need through a separate RID bundle, full
  validation, and that customer's acceptance.
- [ ] Permit redistribution only under MIT, BSD-2-Clause, BSD-3-Clause,
  Apache-2.0, ISC, Python-2.0, or CC0, or for a model under a verified commercial
  license allowing offline redistribution. Block unknown, research-only,
  noncommercial, GPL, AGPL, SSPL, and licenses with unapproved obligations.
- [ ] Bind the complete SBOM, license texts, required notices, and shipped bundle
  digests in a signed release manifest; forbid runtime downloads.
- [ ] Downstream release gate, not US-075 completion: require three normalized,
  out-of-band-confirmed, pairwise-distinct humans. Data coordinator approves
  dataset/review/reconciliation/retention-purge; technical owner approves model
  metrics, security, offline operation, addon integrity, LOQ parity, and every
  customer-machine gate; final user/product owner approves automated UI results
  and UAT.
- [ ] Keep a reusable release manifest binding dataset seal, model/runtime/
  config/addon, app build, supported-layout fingerprints, RID bundles, and
  signed SBOM/license evidence. Create a separate per-customer deployment
  manifest referencing the release digest and binding customer-machine evidence,
  acceptance, and approval. A new customer requires separate acceptance and
  approval without changing the release when bound digests/configuration are
  unchanged. Any change to the dataset seal, model, runtime, configuration,
  addon, app build, layout fingerprint, RID bundle identity/digest, or SBOM/
  license evidence creates a new release requiring fresh approvals.
  Invalid approval blocks its release or deployment; retain only role/status/
  timestamp/manifest digest with no PII/private paths.
- [ ] For each customer-machine deployment, require technical-owner approval of
  installation, bundle digest, fully offline E2E, p95, RAM, path, and security
  evidence, plus final user/product-owner UAT approval on that exact machine.
  An unchanged deployment inherits data-coordinator approval only through bound
  release/dataset digests. Any change to the dataset seal, model, runtime,
  configuration, addon, app build, layout fingerprint, RID bundle identity/
  digest, or SBOM/license evidence creates a new release requiring fresh
  approvals from all three release roles. This downstream gate does not
  determine US-075 completion.

Review:

- Ranking decision #38 now orders every distinct dev-passing candidate by exact-
  match metrics, aggregate CER, smaller total uncompressed logical manifest
  bytes, smaller signed archive bytes, lower CPU p95, then the approved
  lexicographically smallest SHA-256 manifest digest. Identical manifest digests
  are deduplicated first, both size gates remain `1,500,000,000` bytes, and the
  previous ambiguous single-size key is removed.
- Canonical exact-match decision #35 now freezes one versioned canonicalizer for
  labels and predictions: exactly 12 ASCII digits for `citizen_id`, valid
  Gregorian `dd/MM/yyyy` for `birth_date`, and Unicode NFC/trim/single-space
  collapse/uppercase for `full_name` while preserving Vietnamese diacritics,
  hyphens, and token order. It forbids correction, fuzzy matching, spelling
  correction, and accent stripping; invalid labels fail and invalid predictions
  remain mismatches. Executable proof remains pending, and this downstream
  model-evaluation contract does not determine US-075 completion.
- Package lifecycle decisions 25-27 now require a canonical all-file manifest
  signed with detached RSA-PSS/SHA-256, pinned public key/`key_id`, offline
  private key, fail-closed file/path verification, offline signed-only staged
  import with compatibility check and self-test before atomic switch, current
  plus one signed compatible prior, audited technical-owner rollback without
  approval bypass, independent signed-archive and uncompressed-logical-content
  limits of `1,500,000,000` bytes, and no hidden first-run model download,
  installation, or cache warmup. This is a
  downstream package/release gate and does not determine US-075 completion.
- The downstream app-review contract always displays `citizen_id`, `birth_date`,
  and `full_name`; requires separate explicit confirmation of each
  `Cần kiểm tra` field before row commit; permits one row-level confirmation for
  all remaining `Rõ` fields; clears OCR status/confidence, records
  `user-edited` provenance, and requires reconfirmation after any edit; and
  forbids automatic OCR writes to personnel. This UI gate does not determine
  US-075 completion. On 2026-07-12, contract consistency `rg`, targeted
  `git diff --check`, and `scripts/bin/harness-cli story verify US-075` passed;
  Harness reported `Story US-075 verification: pass`.
- Holdout custody is an overall model/release gate and dataset-access contract,
  with the data coordinator as sole custodian/ACL owner. Executable enforcement
  and proof remain pending.
- Retention/purge is owned by the data coordinator and starts from recorded
  `superseded_at`. It applies only to project-controlled OCR artifacts and
  superseded bundles, preserves authoritative scans/workbook, retains aggregate
  tombstones only, and requires distinct second-human zero-artifact/no-residue
  verification.
- `LOQ` is the proper name/model of the current Lenovo LOQ 15IRX9 working
  machine, not a hardware class or minimum customer specification. LOQ parity
  and per-customer acceptance are separate downstream gates and do not alter
  US-075 completion or existing data/security gates.
- Performance/parity decisions #28-30 now define one fresh CPU-only process per
  OS over the ordered 50 cases with no warmup discard; first-load-inclusive
  monotonic E2E timing through structured result; nearest-rank p95 item 48;
  whole-run <=100 ms main-plus-descendant resident/working-set sampling against
  the exact `4,000,000,000`-byte cap; and byte-for-byte canonical Ubuntu/Windows
  parity for ordered result fields and aggregate metrics. Failures, crashes, and
  incomplete telemetry fail closed; timing/RAM/OS fingerprints stay separate.
  Implementation/proof remain downstream and do not determine US-075 completion.
- On 2026-07-12, performance/parity contract consistency `rg`,
  `git diff --check`, and `scripts/bin/harness-cli story verify US-075` passed;
  Harness reported the synthetic self-test passed and
  `Story US-075 verification: pass`.
- Downstream release authorization requires three distinct human roles. The
  reusable release manifest is separate from each per-customer deployment
  manifest; invalid or unbound approval blocks the affected release or
  deployment.
- Platform/license/release decisions #31-33 now require matching canonical
  model/configuration/layout/canonicalizer identities across OSs while the
  `win-x64` and `linux-x64` runtime/RID bundles keep distinct signed digests
  bound into one release manifest. Any change to the bound dataset seal, model,
  runtime, configuration, addon, app build, layout, RID bundle, or SBOM/license
  evidence invalidates the relevant approval and creates a new release. A new
  customer still receives a separate deployment manifest and exact-machine
  acceptance/UAT. Implementation and proof remain downstream from US-075.
- Deployment approval decision #34 now requires the technical owner to approve
  installation, bundle digest, offline E2E, p95, RAM, path, and security
  evidence for each customer machine, and the final user/product owner to
  approve UAT on that exact machine. An unchanged deployment inherits data-
  coordinator approval only through bound release/dataset digests; any change to
  the release-bound set creates a new release requiring fresh approvals from all
  three release roles. Implementation and proof remain downstream and do not
  determine US-075 completion.
- On 2026-07-12, deployment-approval contract consistency `rg`,
  `git diff --check`, and `scripts/bin/harness-cli story verify US-075` passed;
  Harness reported the synthetic self-test passed and
  `Story US-075 verification: pass`.
- On 2026-07-12, platform/license/release contract consistency `rg`,
  `git diff --check`, and `scripts/bin/harness-cli story verify US-075` passed;
  Harness reported the synthetic self-test passed and
  `Story US-075 verification: pass`.
- Acquisition is limited to same-layout real QNDB scans supplied by the
  official-record owner/coordinator. Every eligible group needs an explicit
  reviewed STT mapping to a matching authoritative workbook row plus valid
  workbook truth or approved ledger truth. Inferred, missing, ambiguous,
  unmatched, or unresolved joins fail closed, and the 220 threshold is measured
  only after all eligibility, encryption, and path filters.
- The secondary-review contract now fixes the sample at all 50 holdout cases,
  exactly 24 of 120 non-conflict train cases, and exactly 6 of 30 non-conflict
  dev cases; every sampled case covers `citizen_id`, `birth_date`, and
  `full_name`.
- Train/dev selection occurs from sealed case ids and partition before labels
  or predictions are opened, persists the versioned algorithm and seed digest,
  and rejects excluded-case substitution, row drift, tampering, or equal
  normalized reviewers.
- Executable approved-ledger precedence, canonical ledger/source-inventory
  digests, invalidation, holdout custody/ACL, blinded one-shot evaluation,
  compromise retirement, active-learning implementation, and matching self-test
  proof remain pending; existing story verification does not cover them.
- Downstream dev-to-holdout authorization now binds exactly one deterministic
  frozen candidate to the complete 30-case dev thresholds and zero-failure
  requirements. Passing candidates use the frozen pre-holdout lexicographic
  order of exact-match metrics, aggregate CER, total uncompressed logical
  manifest bytes, signed archive bytes, CPU p95, and lexicographically smallest
  SHA-256 manifest digest. Holdout results never choose a model. Any model/
  runtime/configuration/preprocessing change invalidates authorization and
  returns to dev. Implementation and dev-mismatch taxonomy proof remain pending
  and do not determine US-075 completion.
- The approved downstream review-only pilot holdout pass gate now uses exactly
  50 cases, the exact-match thresholds `49/50` `citizen_id`, `48/50`
  `birth_date`, and `45/50` canonical-normalized `full_name`, zero processing/
  path failures, and exact row reconciliation with no missing row. Missing or
  invalid field predictions remain mismatches; aggregate CER is reported but is
  not a duplicate pass gate. No automatic personnel write is allowed, human
  review remains mandatory, and this does not determine US-075 completion.
- The downstream field-status contract now defaults every OCR field to
  `Cần kiểm tra` and permits `Rõ` only through a frozen per-field threshold that
  achieved 100% precision on dev, with supported layout and valid crop/format.
  Low confidence, abstention, invalid/unsupported input, and manual promotion
  fail closed. Model/UI implementation remains downstream from US-075.
- The approved downstream supported-layout contract now freezes a versioned
  fingerprint allowlist with A4 portrait, rotation, residual-skew, and required-
  landmark tolerances. A3, stitched, missing-landmark, and unknown layouts
  require rescan; no force override exists, and each new layout needs a
  separately validated and released fingerprint. Pipeline implementation and
  proof remain downstream and do not determine US-075 completion.
- On 2026-07-12, supported-layout contract consistency `rg`,
  `git diff --check`, and `scripts/bin/harness-cli story verify US-075` passed;
  Harness reported the synthetic self-test passed and
  `Story US-075 verification: pass`.
- The approved downstream blinded holdout utility gate now requires 100%
  precision among `Rõ` outputs for every target field; one false `Rõ` fails and
  retires all 50 cases. Minimum `Rõ` coverage is `40/50` `citizen_id`, `40/50`
  `birth_date`, and `35/50` canonical-normalized `full_name`; correct outputs
  marked `Cần kiểm tra` do not count. Only aggregate per-field counts,
  precision, coverage, and pass/fail leave the holdout area. Implementation and
  proof remain downstream and do not determine US-075 completion.
- On 2026-07-12, utility-gate consistency `rg`, `git diff --check`, and
  `scripts/bin/harness-cli story verify US-075` passed; Harness reported the
  synthetic self-test passed and `Story US-075 verification: pass`.
- The decision, overview, design, execution plan, and validation contract now
  state the same downstream gates. On 2026-07-12, field-status consistency
  `rg`, `git diff --check`, and
  `scripts/bin/harness-cli story verify US-075` passed; Harness reported the
  synthetic self-test passed and `Story US-075 verification: pass`.
- Final tooling passed `py_compile`, synthetic self-test, independent
  fail-closed review, and `git diff --check`.
- The official workbook still has 299 unique STTs and 156 valid CCCDs; its
  SHA-256 remained unchanged after all read-only checks.
- The current local map contains 20 included units and one explicit A3 layout
  exclusion, but it cannot be accepted as ground truth: all 16 prior reviewed
  CCCD groups require the approved reconciliation. Before complete approved
  resolution, neither scan nor workbook truth is chosen through guessing or
  inference. Two independent scan readers and confirmation by the person
  responsible for the official record are required; eight disagree with
  a valid workbook CCCD and eight have blank or invalid workbook CCCD.
- Until reconciliation is complete in the private ignored ledger, affected
  groups remain outside eligibility and all partitions. Unresolved disagreement
  fails closed.
- Final candidate generation correctly created no new candidate, preview,
  split, or metric output after detecting the conflict. No model training or
  app integration may start from this mapping.
- Reviewer names in generated XLSX files are self-declared metadata, not an
  authentication mechanism. Distinct-human and reviewer-role assignments remain
  explicit out-of-band coordinator and user-approval gates.
- Private root/file modes are `0700`/`0600`; git-ignore and aggregate privacy
  scans passed with zero detected local-value leakage or partial failure output.
- Destination-workspace encryption enforcement and synthetic proof are now
  implemented. Actual cross-platform BitLocker/LUKS success proof remains
  pending before a governed write. Controlled read-only
  originals outside that workspace require approved-path/access/containment/
  validation/digest/no-write proof, not relocation or volume-encryption evidence.
- LibreOffice opened and round-tripped the non-evaluable preview with no stderr
  or ZIP repair. The full repository test suite passed `137/137`.
- Final Codex Security working-tree diff scan completed with full file coverage
  and zero reportable findings after CSV formula neutralization and explicit
  reviewer-identity limitation documentation.

## OCR Local Lab App Readiness Review

- [x] Read the current Harness matrix, OCR stories, and working-tree status.
- [x] Verify OCR benchmark evidence and privacy constraints independently.
- [x] Trace whether the OCR lab is integrated into the app and identify release blockers.
- [x] Record an evidence-backed readiness verdict and smallest next step.

Review:

- Verdict: lab-only; do not add the current OCR recognizer to the app yet.
- Fresh numeric-ensemble run completed 378 crops with zero processing errors;
  numeric shape coverage was `55/84`, but CCCD exact-match remained `0/16`.
- The app and CLI contain no OCR runtime path, model packaging, OCR review gate,
  or OCR-to-personnel mapping. Existing `137/137` .NET tests passed and cover
  the current non-OCR app behavior.
- Smallest next gate: improve and validate exact-match on representative held-out
  labels, then add a review-only pilot path before any automatic personnel write.

## OCR CCCD Local Exact-Match Labels

- [x] Record the high-risk intake and US-074 local-label story packet.
- [x] Inventory the prepared run, label target, and deterministic source keys
  without printing names, filenames, CCCD values, or OCR text.
- [x] Generate a local-only preview change list for CCCD labels and isolate any
  ambiguous or multi-side rows for visual verification.
- [x] Apply only verified CCCD labels to a backed-up local manifest copy.
- [x] Add or reuse the smallest aggregate-only exact-match evaluator needed for
  the labeled manifest.
- [x] Validate label coverage, exact-match counts, local-only privacy, and
  tracked-file diffs; document the result without exposing raw identifiers.

Review:

- Reviewed all 21 CCCD targets locally: 16 verified 12-digit labels, 3 blank
  fields, 1 ambiguous value left unlabeled, and 1 non-page-1 A3 side excluded.
- Backed up the original manifest byte-for-byte, then atomically changed only
  the 16 verified label cells. Local labels, backup, crops, and predictions
  remain ignored.
- Added aggregate-only CCCD exact-match columns to the existing benchmark.
  Labels are joined by the full composite key and never copied to prediction
  CSV or terminal output.
- Numeric-tuned and numeric-ensemble both measured `0/16` exact-match. Their
  prior shape-only results remain `6/21` and `7/21`, proving those valid-shape
  predictions were not correct identifiers.
- `py_compile`, self-test, both 378-crop runs, key/ignore/privacy checks, and
  `git diff --check` passed. Independent privacy review found no label leakage
  or metric issue; its one low path-containment finding was fixed with a shared
  resolve-within guard and revalidated on the full ensemble run.

## OCR CCCD Recovery Iteration

- [x] Record the normal-lane intake and US-073 benchmark-only story.
- [x] Measure CCCD failures with aggregate-only output and use local labels for
  exact-match evaluation when available.
- [x] Test the smallest useful crop, preprocessing, and installed-model
  variants on the current prepared run.
- [x] Keep only the minimal variant that improves the CCCD metric.
- [x] Rerun local checks and document aggregate-only evidence.

Review:

- The prepared run has `0/21` CCCD labels, so results are valid-shape coverage,
  not exact-match accuracy.
- Native-aspect, blue-mask, and shifted-box trials each added the same one key;
  their combined coverage remained `7/21`.
- Retained only shifted box `(0.145, 0.288, 0.410, 0.335)`, reusing
  `en_PP-OCRv5_mobile_rec` at width `320` and the existing recognizer cache.
- Numeric-tuned remains `28/84` with CCCD `6/21`. Numeric-ensemble reached
  `55/84` (65.5%) with CCCD `7/21`, 378 rows, zero errors, and CCCD attempts
  split as current `20` and shifted `1`.
- `py_compile`, self-test, numeric-tuned and numeric-ensemble benchmarks, and
  `git diff --check` passed. No exact-match claim or app integration was made.

## OCR Local Lab Accuracy Iteration

- [x] Record US-072 story context for the local OCR lab improvement.
- [x] Measure current numeric-field failures without printing raw filenames,
  CCCD, or field values.
- [x] Improve the smallest OCR lab layer that moves the metric above 50% on
  the current local dataset.
- [x] Rerun the local benchmark and quick checks.
- [x] Document aggregate-only results and next limit before real runs.

Review:

- Added `--numeric-ensemble` to `tools/ocr-paddle/baseline_recognize.py`.
  It leaves the default and `--numeric-tuned` profiles comparable, keeps raw
  predictions local-only, and adds date-line fallback crops plus numeric
  extraction for birth day/month/year.
- Existing numeric-tuned aggregate on the 21-crop numeric target set remains
  `birth_day 12/21`, `birth_month 7/21`, `birth_year 3/21`, and
  `citizen_id 6/21`, or `28/84`.
- Numeric-ensemble aggregate on the same prepared run improved to
  `birth_day 19/21`, `birth_month 16/21`, `birth_year 13/21`, and
  `citizen_id 6/21`, or `54/84` (64.3%).
- Validation passed: `py_compile`, `baseline_recognize.py --self-test`,
  numeric-tuned run, numeric-ensemble run, and `git diff --check`.
- Next limit: CCCD remains only `6/21`; do not run real app intake until CCCD
  has its own improvement path or a human review gate explicitly accepts that
  weakness.

## OCR Numeric Crop Tightening

- [x] Evaluate page 1 crop boxes for `birth_day`, `birth_month`, `birth_year`,
  and `citizen_id`.
- [x] Keep existing day/month/CCCD crop boxes where tighter boxes reduced
  recognition.
- [x] Widen the birth-year crop after testing showed it was the only crop
  adjustment that improved the target metrics.
- [x] Add a numeric-tuned OCR profile for date and CCCD crops.
- [x] Rerun local PaddleOCR baseline and compare aggregate numeric-shape counts
  against baseline `10/21`, `4/21`, `1/21`, and `0/21`.
- [x] Document the result without printing raw source filenames or field values.

Review:

- Tighter static boxes were tested for `birth_day`, `birth_month`,
  `birth_year`, and `citizen_id`; day/month/CCCD tighter boxes reduced
  recognition, so those boxes remain unchanged.
- The committed `birth_year` box is widened from `(0.505, 0.248, 0.650,
  0.295)` to `(0.485, 0.238, 0.660, 0.302)`.
- Added `--numeric-tuned` to `tools/ocr-paddle/baseline_recognize.py`.
  It keeps the default baseline unchanged and uses field-specific mobile OCR
  settings only when requested.
- Final numeric-tuned result on the same 20-PDF batch:
  `birth_day` improved from 10/21 to 12/21, `birth_month` improved from 4/21
  to 7/21, `birth_year` improved from 1/21 to 3/21, and `citizen_id` improved
  from 0/21 to 6/21.
- Validation run: `tools/ocr-paddle/data/prep/20260708-170558` produced 20 PDFs,
  21 page images, 378 crops, and a 378-crop numeric-tuned baseline with no
  per-crop errors. Raw predictions remain local-only and ignored.

## OCR Crop QA And Baseline

- [x] Generate a 20-PDF local crop QA run from `data/training/`.
- [x] Inspect crop output structurally without exposing raw field values.
- [x] Add a minimal PaddleOCR crop recognition baseline script.
- [x] Run the baseline on the 20-PDF crop manifest and write local ignored
  predictions plus aggregate stats.
- [x] Decide which fields should be labeled or fine-tuned first.

Review:

- Generated local run `tools/ocr-paddle/data/prep/20260708-162546`.
- Crop QA produced 20 PDFs, 21 page images, 378 crops, 18 fields, and no
  missing crop files. One PDF produced an extra page unit after two-up split.
- Added `tools/ocr-paddle/baseline_recognize.py`. It writes predictions to
  `paddle_baseline_predictions.local.csv` and aggregate stats to
  `paddle_baseline_summary.csv` inside the ignored run folder.
- Baseline validation passed: `py_compile`, `git diff --check`, synthetic
  baseline self-test, and 378-crop batch run. Batch runtime was about 11s with
  zero per-crop errors.
- Aggregate numeric-shape result shows crop quality is not ready for fine-tune:
  `birth_day` valid numeric shape 10/21, `birth_month` 4/21, `birth_year` 1/21,
  `citizen_id` 0/21, `phone` 0/21, and `issue_date` 0/21.
- Decision: do not fine-tune on this crop set yet. First tighten or split crop
  boxes for numeric fields so handwritten values are isolated from printed
  labels, dotted lines, and neighboring form text.
- First labeling/fine-tune priority after crop tightening: birth date fields
  and CCCD because they are easy to validate mechanically. Full name comes next;
  long address/free-text fields should wait until crop alignment and numeric
  recognition are stable.

## OCR Dataset Prep Script

- [x] Commit the current PaddleOCR lab setup checkpoint before adding dataset prep code.
- [x] Add a local PDF-to-field-crop dataset prep script under `tools/ocr-paddle/`.
- [x] Document the script usage and ignored output locations.
- [x] Run syntax checks and a small local dry run without printing raw field values.

Review:

- Checkpoint commit created: `9bad165 Add PaddleOCR lab checkpoint`.
- Added `tools/ocr-paddle/prepare_dataset.py` for local fixed-field crop prep.
- Script defaults to `data/training/`, writes ignored runs under
  `tools/ocr-paddle/data/prep/<run-id>/`, and uses doc ids instead of source
  filenames in crop names.
- Current crop set is intentionally page 1 only. Add page 2 boxes after page 1
  crop QA is accepted.
- Validation passed: `py_compile`, script `--self-test`, `git diff --check`,
  and a 2-PDF dry run produced 2 page images, 36 field crops, a review manifest,
  and a contact sheet without printing source filenames or OCR field values.

## Hugging Face Skill Routing For OCR

- [x] Read installed HF-related skills and classify usefulness for current OCR.
- [x] Check whether the `hf` CLI binary is installed.
- [x] Choose the smallest useful subset for the local, sensitive-data workflow.

Review:

- Use now: `hf-cli` guidance only for local Hub/cache commands when needed;
  the `hf` binary is not installed, and no Hub upload/login is needed for the
  current sensitive customer PDFs.
- Use now: `huggingface-datasets` concepts for dataset shape/validation, but
  keep the actual OCR crop dataset local under ignored folders.
- Use later: `huggingface-vision-trainer` only if fixed template crops fail and
  we need a small detector/segmenter for fields; start candidates are
  `ustc-community/dfine-small-coco` for detection or
  `timm/mobilenetv3_small_100.lamb_in1k` for classification.
- Use later: `hf-mem` only for Hub safetensors/GGUF model sizing; it does not
  apply to current PaddleOCR `.pdiparams` weights.
- Use later: `huggingface-community-evals` only for LLM/VLM evals; current OCR
  needs a custom local field/CER evaluator instead.
- Skip for this OCR path: `huggingface-llm-trainer`, `trl-training`, and
  `huggingface-trackio`; they are useful for future assistant/LLM work or cloud
  training, not for the offline crop-recognition baseline.

Next:

- Build local dataset prep/eval scripts first. Revisit `huggingface-vision-trainer`
  only if template alignment/crop heuristics are not enough.

## PDF Training Batch Inspection

- [x] Inventory files under `data/training/`.
- [x] Check page counts, PDF health, and batch size.
- [x] Render representative pages for layout/OCR suitability review.
- [x] Summarize training readiness without exposing raw personal data.

Review:

- Batch contains 197 PDF files under one training folder, total size 234 MB.
- All 197 PDFs are readable, unencrypted, image-only scans with no text layer.
- Page count: 196 files have 2 pages; 1 file has 4 pages; total 396 pages.
- Scan source is consistent: `TOSHIBA e-STUDIO457`, `SECnvtToPDF V1.0`.
- Embedded images are 300 DPI RGB JPEG. Most pages are A4 scans
  2473x3497; 3 files are A3/two-up style outliers at 4953x3497.
- Rendered representative pages show a mostly fixed QNDB form layout with
  legible handwriting and enough consistency for crop-field recognition.
- BBox check shows A3 outliers must be normalized by content bbox before fixed
  crops; most A4 pages are suitable for template crop/alignment.
- Filename pattern is useful as a weak full-name seed: every file has an
  ordinal prefix, non-ASCII Vietnamese name text, and most have a date suffix.
- No raw names, CCCD, or personal field values were copied into this review.

Next:

- Build an ignored local dataset-prep script that renders PDFs, normalizes A3
  pages to the content bbox, crops known fields, and emits local label review
  files under `tools/ocr-paddle/data/`.

## Lightweight OCR Fine-Tune Prep

- [x] Add a minimal PaddleOCR lab setup outside the product app.
- [x] Install/download the baseline lightweight recognition model locally.
- [x] Run a smoke check that proves Latin-name and 12-digit OCR can execute.
- [x] Document validation result and next dataset step.

Review:

- Added `tools/ocr-paddle/` with local setup, pinned PaddleOCR CPU dependencies,
  and a recognition-only smoke script.
- Setup creates `.ocr-paddle-venv` and caches model files under
  `tools/ocr-paddle/models/`, both ignored by git.
- Validation passed: `tools/ocr-paddle/setup.sh` installed dependencies,
  downloaded `latin_PP-OCRv5_mobile_rec`, and recognized `Nguyen Van An
  012345678901` using input shape `3x48x960`.
- Full OCR detector path hit a Paddle oneDNN runtime error on
  `PP-OCRv5_mobile_det`; current plan intentionally avoids detector for fixed
  forms and uses crop-field recognition first.
- Next dataset step: place customer PDFs under `tools/ocr-paddle/data/`, render
  pages, crop known fields, and create PaddleOCR label files in
  `crop_path<TAB>expected text` format.

## Scan/PDF/Image Intake Removal Review

- Removed the remaining app-side scan/PDF/image intake branches and labels.
- Deleted the local sidecar tooling, calibration outputs, benchmark outputs, and related story packets.
- Deleted the C# sidecar service and its tests.
- Removed local Ollama vision models used for the failed experiment.
- Validation passed: repository scan found no remaining scan-text/model experiment keywords outside build artifacts.
- Validation passed: `ollama list` is empty after removing the local vision model.
- Validation passed: `dotnet build ReserveForce.sln` succeeded with 0 warnings and 0 errors.
- Validation passed: `dotnet test ReserveForce.sln --no-build` passed 137 tests.
- Validation passed: `timeout 10s dotnet run --project src/ReserveForce.App/ReserveForce.App.csproj --no-build` reached timeout with no stderr.

## Hugging Face Skills Install

- [x] Install OCR/local fine-tune skills: `huggingface-vision-trainer`, `huggingface-datasets`, `hf-mem`, `hf-cli`, `huggingface-community-evals`.
- [x] Install future LLM fine-tune skills: `huggingface-llm-trainer`, `trl-training`, `huggingface-trackio`.
- [x] Verify installed skill directories exist.
- [x] Document result and restart note.

Review:

- Installed 8 Hugging Face skills into `/home/nguyenthanhhuy/.codex/skills`.
- Verification passed: every installed skill has `SKILL.md`.
- Restart Codex before relying on the newly installed skills in a fresh task.
