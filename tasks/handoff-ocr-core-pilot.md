# Handoff OCR Core Pilot

## Trạng thái

- Branch: `codex/ocr-core-pilot`
- Base checkpoint before the current working tree: `652b3fe`
- Chưa push, mở PR hoặc merge.
- OCR hiện vẫn là lab-only; CCCD exact-match đã xác minh vẫn `0/16`; chưa có
  governed data run, training hoặc app integration.
- Destination-workspace encryption preflight đã được thực thi: LUKS1/LUKS2
  every-branch hoặc BitLocker `FullyEncrypted` + protection `On`, pre-write,
  private atomic output và synthetic fail-closed proof. Positive proof trên
  LUKS/BitLocker thật và Windows private-permission proof vẫn pending.
- Controlled-original preflight đã được thực thi cho PDF/XLSX: approved
  read-only roots, no symlink/escape, type checks, stable identity, canonical
  SHA-256 inventory và before/after no-change proof. Governed source-store
  approval/ACL proof vẫn pending.
- Candidate/preview flow đã bỏ prior-label truth, bắt buộc private ledger, áp
  dụng workbook-versus-ledger CCCD precedence và bind canonical source/
  workbook/ledger/algorithm provenance để stale split/review fail closed. Đây
  là procedural synthetic proof; real 16-conflict reconciliation, authenticated
  coordinator approval và approved dataset seal vẫn pending.
- Working tree chứa contract/docs chưa commit. Giữ nguyên mọi thay đổi ngoài phạm vi, đặc biệt không stage toàn bộ `tasks/lessons.md`.
- Root thread còn một unfinished goal cũ ở trạng thái `blocked`; `create_goal` không thể thay objective. Session mới phải đọc handoff này rồi tạo goal mới khi không còn unfinished goal trong thread mới.

## Bootstrap session mới

Đọc theo thứ tự:

1. `tasks/lessons.md`
2. `tasks/todo.md`
3. `docs/decisions/0010-ocr-core-pilot-validation-gates.md`
4. Toàn bộ `docs/stories/US-075-ocr-core-pilot-dataset-foundation/`
5. `tools/ocr-paddle/README.md`
6. `README.md`, các tài liệu Harness bắt buộc và `scripts/bin/harness-cli query matrix`
7. `scripts/bin/harness-cli query interventions` để xác nhận approvals `#1-38`

Không cần grill lại. ADR 0010, US-075, `tasks/todo.md` và approvals `#1-38` là contract của goal final.

## Goal final

Implement OCR Core Pilot local/offline, review-only cho QNDB. Không auto-write, không đoán label, không mở holdout sớm và không hạ bất kỳ gate nào.

### Data và governance

- PII/crops/labels/predictions/checkpoints/temp chỉ ở workspace BitLocker/LUKS, private và git-ignored; originals/workbook chỉ đọc với containment, validation, hashes và no-write proof.
- Reconcile 16 CCCD bằng hai scan readers và official owner thứ ba, pairwise-distinct; dùng approved STT ledger/workbook precedence và bind source/ledger/workbook/seal digests.
- Thu ít nhất 220 eligible groups; explicit STT only; seal đúng 200 thành 120 train/30 dev/50 holdout; conflict groups train-only.
- Primary review mọi label; secondary toàn bộ holdout và deterministic 24 train/6 dev.
- Tối đa một active-learning round: đúng 50 double-reviewed CCCD/date crops từ fresh historically-disjoint groups, `active_train` only.
- Data coordinator giữ one-shot blinded holdout. Fail/interruption/compromise retire toàn bộ 50; cycle mới cần user approval và 50 fresh groups. Retention/purge 90 ngày có second-human verification.

### OCR architecture tối giản

- Giữ PDF/PNG/JPG intake nhưng bundle renderer đã pin/license; không phụ thuộc executable trên `PATH`.
- Thay border trim/static release crops bằng OpenCV landmark registration/homography.
- Chỉ nhận allowlisted A4 portrait: aspect `<=3%`, rotation bội `90` độ, residual skew `<=3` độ, landmarks `<=3%`. Reject A3/two-up/stitched/unknown; không override.
- Một digit-only mobile CTC recognizer cho CCCD/date và một Latin PP-OCRv5-compatible recognizer cho tên; không VLM/full-page detector trong release path.
- Baseline first. Sửa crop/layout trước; chỉ fine-tune local recognition errors trên valid crops. Pin seeds/env/config/digests, CPU export, no cloud/HF upload/runtime download.
- Canonicalizer: CCCD 12 ASCII digits; date valid `dd/MM/yyyy`; name NFC, trim, collapse whitespace, uppercase, giữ dấu/gạch nối/thứ tự; no fuzzy correction.

### Exact gates

- Dev 30: CCCD `30/30`, date `>=29/30`, name `>=27/30`, zero invalid/missing/process errors.
- `Rõ`: 100% dev precision; chọn threshold có coverage lớn nhất, hòa chọn threshold cao hơn. Dev coverage `>=24/30`, `24/30`, `21/30`.
- Candidate ranking: exact ID/date/name giảm dần; CER, uncompressed bytes, archive bytes, CPU p95 tăng dần; cuối cùng SHA-256 manifest nhỏ nhất theo lexicographic. Dedupe digest trước và freeze trước holdout.
- Holdout 50: CCCD `>=49/50`, date `>=48/50`, name `>=45/50`, exact rows, zero path/process failures. Mọi `Rõ` phải đúng; một false `Rõ` làm fail. Coverage `>=40/50`, `40/50`, `35/50`.

### Bundle, platform và app

- Self-contained CPU-only `win-x64`/`linux-x64` worker, strict bounded JSONL.
- Canonical all-file manifest + SBOM/licenses/notices, detached RSA-PSS/SHA-256, pinned public key/key_id; private key offline ngoài repo/máy khách.
- Offline stage, verify, self-test, atomic switch; current + one prior. Archive và uncompressed total đều `<=1,500,000,000` bytes; không hidden download/cache.
- LOQ parity dùng cùng canonical model/config/layout/canonicalizer identities, distinct signed RID digests và byte-identical outputs.
- Fresh CPU process, no warmup discard; p95 item 48 `<=5s/page`; process-tree memory sampling `<=100ms`, peak `<=4,000,000,000` bytes; zero failures.
- Mỗi customer machine cần deployment acceptance/UAT riêng. Bất kỳ release-bound digest/evidence change nào tạo release mới và fresh approvals.
- Reuse staging/review, `PersonnelCrudService`, `source_raw_json`, encrypted DB/audit/backup/export; tránh schema change.
- UI luôn hiện ba field/crop/status/confidence. `Cần kiểm tra` xác nhận từng field; `Rõ` có thể row-confirm. Edit reset OCR status/confidence, gắn `user-edited`, yêu cầu reconfirm. Chỉ commit sau mọi confirmation.

## Implementation order

1. Finish positive encryption and governed source-store ACL/path proof, then governed dataset
   foundation: ledger/source inventory, 220 gate, exact reviews và seal.
2. Shared OCR core: canonicalizer, layout fingerprint/registration, deterministic crops và full three-field evaluator/calibration.
3. Frozen baselines và local fine-tune only-if-needed; đạt toàn bộ dev gates.
4. Signed offline RID workers/bundles và app review-only integration.
5. One-shot holdout, cross-OS/resource proof, customer deployment acceptance, approvals và purge.

## Code gaps phải xử lý trước governed run

- `review_benchmark.py` vẫn gate `>=200`; ledger authority/binding synthetic đã
  có nhưng chưa gate 220, real approved seal, 24/6 sampling, complete independent
  labels, governed holdout hoặc active-train enforcement.
- `prepare_dataset.py` vẫn trim/static crop và split wide/A3; đã có controlled-
  original read-only preflight nhưng chưa fingerprint, rotation/deskew/landmarks.
- `baseline_recognize.py` còn implicit model resolution/env selection, CCCD-only exact evaluator và chưa có calibrated `Rõ/Cần kiểm tra`.
- App chưa có OCR worker/bundle verifier/review UI. Current self-test không chứng minh contract mới.

## Required validation và hardening

- Tests cho encryption/ledger/seal invalidation, 220-to-200 leakage, review completeness/identity, canonicalization, registration/layout negatives, exact metrics/status/tie-break, holdout custody/retirement, bundle signature/tamper/path/size/license, worker/app confirmation/edit/no-auto-write, timeout/cancel/cleanup/no-network, parity/p95/RAM, deployment và purge.
- Chạy Python compile/self-tests, full `dotnet test`, UI/E2E, XLSX type/formula/openability, privacy/git-ignore scans, malformed/oversized input tests và Codex Security diff scan.
- Trước external tool, dùng Harness tool query. Cập nhật Harness story/trace/todo theo từng phase.

## Next safe action

Lấy positive LUKS/BitLocker thật, Windows private-permission proof và governed
approved-path/read-only ACL evidence; đồng thời hoàn thành real private ledger
cho 16 conflict với out-of-band approval và approved dataset-seal binding. Sau
đó nâng gate cohort lên 220. Không chạy governed real data, train hoặc tích hợp
app trước khi các phase-1 proof cùng có evidence.

## Commands kiểm tra hiện tại

```bash
git diff --check
scripts/bin/harness-cli story verify US-075
scripts/bin/harness-cli audit
```
