# Documentation Map

[PROJECT_STATUS.md](PROJECT_STATUS.md) is the concise authority for the
current implemented product, proof snapshot, known gaps, and next work.

## Main Files

- `HARNESS.md`: how humans and agents collaborate.
- `FEATURE_INTAKE.md`: how prompts become tiny, normal, or high-risk work.
- `ARCHITECTURE.md`: implemented components, dependencies, and data boundaries.
- `TEST_MATRIX.md`: durable proof snapshot; live story detail is queried with
  `scripts/bin/harness-cli query matrix`.
- `HARNESS_BACKLOG.md`: dated backlog snapshot; live records come from
  `scripts/bin/harness-cli query backlog`.
- `GLOSSARY.md`: shared terms.

## Folders

- `product/`: product-specific template and workflow rules.
- `stories/`: feature packets and backlog.
- `decisions/`: durable decisions and tradeoffs.
- `DEMO.md`: Windows pilot package and operator walkthrough.
- `templates/`: reusable spec-intake, story, plan, decision, and validation
  formats.

## Historical Inputs

`../SPEC_v0.3.md` and `../DB_SCHEMA_v0.2.md` preserve earlier requirements and
schema design. They are not current-state authority.
