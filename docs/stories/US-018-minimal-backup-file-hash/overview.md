# US-018 Minimal Backup File Hash Metadata

## Status

implemented

## Lane

high-risk

## Product Contract

Pre-import backup metadata includes a SHA-256 hash of the generated `.rfbackup` file.

## Scope

- Store a backup file hash on the existing minimal backup metadata row.
- Assert the stored hash matches the generated backup file.

## Out Of Scope

- Hash-chain audit.
- Restore-time integrity checks.
- Backup encryption.
