using Microsoft.EntityFrameworkCore;

namespace ReserveForce.Data;

public sealed class ReserveForceDbContext(DbContextOptions<ReserveForceDbContext> options) : DbContext(options)
{
    public DbSet<QuanNhan> QuanNhan => Set<QuanNhan>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<ImportRow> ImportRows => Set<ImportRow>();
    public DbSet<DataQualityIssue> DataQualityIssues => Set<DataQualityIssue>();
    public DbSet<ImportConflict> ImportConflicts => Set<ImportConflict>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ImportBackup> ImportBackups => Set<ImportBackup>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<QuanNhan>(entity =>
        {
            entity.ToTable("quan_nhan");

            entity.HasKey(person => person.Id);

            entity.Property(person => person.Id).HasColumnName("id");
            entity.Property(person => person.CitizenId).HasColumnName("citizen_id");
            entity.Property(person => person.CitizenIdNormalized).HasColumnName("citizen_id_normalized");
            entity.Property(person => person.FullName).HasColumnName("full_name").IsRequired();
            entity.Property(person => person.FullNameNormalized).HasColumnName("full_name_normalized").IsRequired();
            entity.Property(person => person.SourceRawJson).HasColumnName("source_raw_json");
            entity.Property(person => person.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(person => person.UpdatedAt).HasColumnName("updated_at").IsRequired();
            entity.Property(person => person.DeletedAt).HasColumnName("deleted_at");

            entity.HasIndex(person => person.CitizenIdNormalized)
                .IsUnique()
                .HasDatabaseName("idx_quan_nhan_citizen_id_unique_when_present")
                .HasFilter("citizen_id_normalized IS NOT NULL AND citizen_id_normalized <> ''");
        });

        modelBuilder.Entity<ImportBatch>(entity =>
        {
            entity.ToTable("import_batch");

            entity.HasKey(batch => batch.Id);

            entity.Property(batch => batch.Id).HasColumnName("id");
            entity.Property(batch => batch.SourceType).HasColumnName("source_type").IsRequired();
            entity.Property(batch => batch.Status).HasColumnName("status").IsRequired();
            entity.Property(batch => batch.TotalRows).HasColumnName("total_rows").IsRequired();
            entity.Property(batch => batch.SuccessRows).HasColumnName("success_rows").IsRequired();
            entity.Property(batch => batch.WarningRows).HasColumnName("warning_rows").IsRequired();
            entity.Property(batch => batch.ErrorRows).HasColumnName("error_rows").IsRequired();
            entity.Property(batch => batch.ConflictRows).HasColumnName("conflict_rows").IsRequired();
            entity.Property(batch => batch.SkippedRows).HasColumnName("skipped_rows").IsRequired();
            entity.Property(batch => batch.StartedAt).HasColumnName("started_at").IsRequired();
        });

        modelBuilder.Entity<ImportRow>(entity =>
        {
            entity.ToTable("import_row");

            entity.HasKey(row => row.Id);

            entity.Property(row => row.Id).HasColumnName("id");
            entity.Property(row => row.ImportBatchId).HasColumnName("import_batch_id").IsRequired();
            entity.Property(row => row.SheetName).HasColumnName("sheet_name").IsRequired();
            entity.Property(row => row.RowNumber).HasColumnName("row_number").IsRequired();
            entity.Property(row => row.Stt).HasColumnName("stt");
            entity.Property(row => row.CitizenIdNormalized).HasColumnName("citizen_id_normalized");
            entity.Property(row => row.CommitOutcome).HasColumnName("commit_outcome");
            entity.Property(row => row.RawJson).HasColumnName("raw_json").IsRequired();
            entity.Property(row => row.CreatedAt).HasColumnName("created_at").IsRequired();

            entity.HasOne(row => row.ImportBatch)
                .WithMany(batch => batch.Rows)
                .HasForeignKey(row => row.ImportBatchId);
        });

        modelBuilder.Entity<DataQualityIssue>(entity =>
        {
            entity.ToTable("data_quality_issue");

            entity.HasKey(issue => issue.Id);

            entity.Property(issue => issue.Id).HasColumnName("id");
            entity.Property(issue => issue.ImportBatchId).HasColumnName("import_batch_id");
            entity.Property(issue => issue.ImportRowId).HasColumnName("import_row_id");
            entity.Property(issue => issue.Severity).HasColumnName("severity").IsRequired();
            entity.Property(issue => issue.IssueCode).HasColumnName("issue_code").IsRequired();
            entity.Property(issue => issue.FieldName).HasColumnName("field_name");
            entity.Property(issue => issue.Message).HasColumnName("message").IsRequired();
            entity.Property(issue => issue.Status).HasColumnName("status").IsRequired();
            entity.Property(issue => issue.CreatedAt).HasColumnName("created_at").IsRequired();

            entity.HasIndex(issue => issue.ImportBatchId);
            entity.HasIndex(issue => issue.ImportRowId);
            entity.HasIndex(issue => issue.IssueCode);
        });

        modelBuilder.Entity<ImportConflict>(entity =>
        {
            entity.ToTable("import_conflict");

            entity.HasKey(conflict => conflict.Id);

            entity.Property(conflict => conflict.Id).HasColumnName("id");
            entity.Property(conflict => conflict.ImportBatchId).HasColumnName("import_batch_id").IsRequired();
            entity.Property(conflict => conflict.ImportRowId).HasColumnName("import_row_id").IsRequired();
            entity.Property(conflict => conflict.ExistingQuanNhanId).HasColumnName("existing_quan_nhan_id").IsRequired();
            entity.Property(conflict => conflict.ConflictType).HasColumnName("conflict_type").IsRequired();
            entity.Property(conflict => conflict.Status).HasColumnName("status").IsRequired();
            entity.Property(conflict => conflict.ResolvedAction).HasColumnName("resolved_action");
            entity.Property(conflict => conflict.ResolvedAt).HasColumnName("resolved_at");
            entity.Property(conflict => conflict.CreatedAt).HasColumnName("created_at").IsRequired();

            entity.HasIndex(conflict => conflict.ImportBatchId);
            entity.HasIndex(conflict => conflict.ImportRowId);
            entity.HasIndex(conflict => conflict.Status);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_log");

            entity.HasKey(log => log.Id);

            entity.Property(log => log.Id).HasColumnName("id");
            entity.Property(log => log.ActorUserId).HasColumnName("actor_user_id");
            entity.Property(log => log.Action).HasColumnName("action").IsRequired();
            entity.Property(log => log.EntityType).HasColumnName("entity_type").IsRequired();
            entity.Property(log => log.EntityId).HasColumnName("entity_id");
            entity.Property(log => log.Summary).HasColumnName("summary");
            entity.Property(log => log.ChangedFieldsJson).HasColumnName("changed_fields_json");
            entity.Property(log => log.PreviousHash).HasColumnName("previous_hash");
            entity.Property(log => log.EntryHash).HasColumnName("entry_hash");
            entity.Property(log => log.CreatedAt).HasColumnName("created_at").IsRequired();

            entity.HasIndex(log => log.Action);
            entity.HasIndex(log => log.EntityId);
        });

        modelBuilder.Entity<ImportBackup>(entity =>
        {
            entity.ToTable("import_backup");

            entity.HasKey(backup => backup.Id);

            entity.Property(backup => backup.Id).HasColumnName("id");
            entity.Property(backup => backup.ImportBatchId).HasColumnName("import_batch_id");
            entity.Property(backup => backup.BackupFileName).HasColumnName("backup_file_name").IsRequired();
            entity.Property(backup => backup.BackupPath).HasColumnName("backup_path").IsRequired();
            entity.Property(backup => backup.BackupFileHash).HasColumnName("backup_file_hash").IsRequired();
            entity.Property(backup => backup.BackupType).HasColumnName("backup_type").IsRequired();
            entity.Property(backup => backup.CreatedAt).HasColumnName("created_at").IsRequired();

            entity.HasIndex(backup => backup.ImportBatchId);
        });
    }
}
