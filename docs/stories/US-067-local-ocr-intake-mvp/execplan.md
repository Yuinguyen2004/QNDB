# Exec Plan

## Goal

Build the smallest local OCR import path that demonstrates scanned/PDF/image personnel-list intake through the same review, commit, and export safeguards used by existing Excel import paths.

## Scope

In scope:

- Local sidecar contract for VietOCR + DeepDoc.
- PDF/PNG/JPG/JPEG input.
- One file per run, maximum 20 pages or 200 detected rows.
- Printed table/list documents and best-effort handwriting inside clear table/form layouts.
- Synthetic PDF/image fixtures for repeatable demo proof.
- OCR staging into existing review rows.
- Clear UI status text for OCR progress and failure.

Out of scope:

- Cloud OCR.
- Customer packaging.
- Model training.
- Free-form handwriting recognition.
- Background queue, cancel, or precise progress bar.
- Large batch processing.

## Risk Classification

Risk flags:

- Data model: OCR metadata is persisted in source JSON.
- Audit/security: scanned files contain sensitive personnel data and must remain local.
- Existing behavior: OCR rows reuse review, commit, conflict, and export paths.
- Cross-platform: sidecar dependencies affect desktop runtime behavior.
- Weak proof: customer samples are not available yet.
- Multi-domain: import, UI, storage metadata, validation, and export are involved.

Hard gates:

- Audit/security.
- Data import boundary.

## Work Phases

1. Discovery: map existing Excel review pipeline and sidecar requirements.
2. Design: define OCR sidecar JSON contract and staging adapter.
3. Synthetic fixture: create deterministic PDF/PNG/JPG inputs from fake personnel data.
4. Sidecar shell: add local sidecar invocation and parse response.
5. Staging: convert OCR candidates into review draft rows with warnings.
6. UI: add OCR intake card, status text, and source text panel where useful.
7. Verification: focused tests, full test suite, synthetic OCR smoke, export openability.
8. Harness update: story status, proof matrix, trace, and lessons if friction appears.

## Stop Conditions

Pause for human confirmation if:

- VietOCR + DeepDoc cannot run locally on the current machine without heavy setup.
- OCR quality on synthetic fixtures is too poor to prove the demo flow.
- The existing review grid cannot be reused without a large UI rewrite.
- Implementing OCR requires storing source images inside the database.
- Customer samples arrive and contradict the table/list-first assumption.
