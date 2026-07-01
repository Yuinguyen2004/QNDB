# US-016 Minimal Import Backup History Row

## Status

implemented

## Lane

high-risk

## Product Contract

The import pipeline records one durable metadata row for the SQLite backup created before committing an official workbook import.

## Scope

- Store `import_batch_id`, `backup_path`, and `created_at`.
- Assert the metadata row points to the generated `.rfbackup` file.

## Out Of Scope

- Restore workflow.
- Backup encryption.
- Retention and cleanup policy.
