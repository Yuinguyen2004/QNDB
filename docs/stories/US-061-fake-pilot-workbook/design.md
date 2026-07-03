# Design

## Domain Model

No database schema change. The fake workbook is a training fixture, not product data.

## Application Flow

1. CLI receives `fake-workbook --template <official.xlsx> --output <fake.xlsx>`.
2. Generator copies the template to the output path.
3. Generator clears row content from visible business sheets starting at row 8.
4. Generator writes deterministic fake rows to sheets 1, 4, and 5.
5. Existing import review pipeline validates the fake workbook.

## Interface Contract

```text
fake-workbook --template <official.xlsx> --output <fake.xlsx>
```

The command refuses to overwrite an existing output file.

## Data Model

No schema change.

## UI / Platform Impact

CLI only for this slice. Packaging can call the command later.

## Observability

No audit record because no app database is mutated.

## Alternatives Considered

1. Commit a generated `.xlsx`: rejected because `data/` and `QNDB_*.xlsx` are intentionally ignored and generation is safer for local official templates.
2. Random fake data: rejected because validation smoke needs stable expected counts.
