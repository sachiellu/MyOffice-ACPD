using Microsoft.EntityFrameworkCore;
using MyOfficeAcpd.Models;

namespace MyOfficeAcpd.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<MyOfficeAcpdAccount> MyOfficeAcpd => Set<MyOfficeAcpdAccount>();
    public DbSet<AccountAuditLog> AccountAuditLogs => Set<AccountAuditLog>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MyOfficeAcpdAccount>(entity =>
        {
            entity.ToTable("MyOffice_ACPD");
            entity.HasKey(e => e.AcpdSid);
            entity.Property(e => e.AcpdSid).HasColumnName("ACPD_SID").HasMaxLength(20);
            entity.Property(e => e.AcpdCname).HasColumnName("ACPD_Cname").HasMaxLength(60).IsRequired();
            entity.Property(e => e.AcpdEmail).HasColumnName("ACPD_Email").HasMaxLength(60).IsRequired();
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<AccountAuditLog>(entity =>
        {
            entity.ToTable("AccountAuditLogs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AccountId).HasMaxLength(20).IsRequired();
            entity.Property(e => e.OldName).HasMaxLength(60).IsRequired();
            entity.Property(e => e.NewName).HasMaxLength(60).IsRequired();
            entity.Property(e => e.OldEmail).HasMaxLength(60).IsRequired();
            entity.Property(e => e.NewEmail).HasMaxLength(60).IsRequired();
            entity.Property(e => e.ChangedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.ToTable("IdempotencyRecords");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RequestKey)
                .HasMaxLength(64)
                .IsRequired()
                .UseCollation("Latin1_General_100_BIN2");
            entity.HasIndex(e => e.RequestKey).IsUnique();
            entity.Property(e => e.RequestName).HasMaxLength(60).IsRequired();
            entity.Property(e => e.RequestEmail).HasMaxLength(60).IsRequired();
            entity.Property(e => e.AccountId).HasMaxLength(20).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });
    }
}