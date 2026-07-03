# Overview

## Current Behavior

The app and CLI open a local SQLite database without encryption. Backups are created with SQLite backup into plain `.rfbackup` files.

## Target Behavior

The data layer can create and open a file-backed SQLite database with a user-supplied passphrase, without persisting the passphrase. Backups created from an encrypted database remain encrypted and require the same passphrase to open.

## Affected Users

- Local pilot operator.

## Affected Product Docs

- `docs/product/official-excel-template.md`

## Non-Goals

- UI passphrase prompt.
- OS keychain storage.
- Login, roles, or multi-user access.
- Re-encrypting existing unencrypted databases.
