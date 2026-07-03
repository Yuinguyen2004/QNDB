# Exec Plan

## Goal

Create the smallest real encrypted SQLite foundation for the pilot.

## Scope

In scope:

- SQLCipher-backed SQLite provider wiring.
- DbContext option helper for plain test/dev databases and encrypted pilot databases.
- File-backed encrypted database creation/open proof.
- Encrypted backup proof.
- No passphrase persistence.

Out of scope:

- UI passphrase prompt.
- Migration/versioning.
- Existing database conversion.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Existing behavior.
- Weak proof.

Hard gates:

- Audit/security.

## Work Phases

1. Register high-risk story in Harness.
2. Add encryption provider wiring.
3. Route database option creation through one helper.
4. Add tests proving passphrase-required open and encrypted backup behavior.
5. Run validation and record Harness evidence.

## Stop Conditions

Pause for human confirmation if:

- SQLCipher is unavailable on the target .NET runtime.
- Encryption cannot be proven by opening with wrong/no passphrase.
- Existing unencrypted tests require broad rewrite.
