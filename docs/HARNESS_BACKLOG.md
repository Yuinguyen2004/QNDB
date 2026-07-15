# Harness Backlog

The durable backlog returned by `scripts/bin/harness-cli query backlog` is the
source of truth. This file preserves the reusable item format and only a dated,
non-authoritative snapshot.

## Template

```md
## Missing Harness Capability

### Title

Short name.

### Discovered While

Task or story that exposed the gap.

### Current Pain

What was hard, repeated, ambiguous, or unsafe?

### Suggested Improvement

What should be added or changed?

### Risk

Tiny, normal, or high-risk.

CLI value: `--risk tiny`, `--risk normal`, or `--risk high-risk`.

### Status

proposed | accepted | implemented | rejected
```

## Snapshot: 2026-07-13

`scripts/bin/harness-cli query backlog` reported these open items:

| ID | Title | Status | Risk |
| --- | --- | --- | --- |
| 2 | Register security scan provider | proposed | tiny |
| 3 | OCR prep layout eligibility and alignment | proposed | normal |
