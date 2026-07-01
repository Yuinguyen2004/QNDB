# US-021 Minimal Backup Hash Verification

## Status

implemented

## Lane

high-risk

## Product Contract

Backup metadata can be checked against the backup file hash and returns false when the file changes.

## Scope

- Verify stored SHA-256 against the backup file.
- Return false for missing or modified backup files.

## Out Of Scope

- Restore workflow.
- Hash-chain audit.
- Backup encryption.
