# Design

`BackupRestoreService` already creates a before-restore backup before copying the selected backup into the current SQLite connection.

The missing piece is after-copy evidence repair:

1. Snapshot the before-restore backup metadata before restore.
2. Run SQLite native restore.
3. Clear the EF tracker.
4. Insert the before-restore backup row into the restored database when absent.
5. Insert one `RESTORE_COMPLETED` audit row.

This keeps the fix local to restore orchestration and avoids changing backup creation, UI, schema, or CLI behavior.
