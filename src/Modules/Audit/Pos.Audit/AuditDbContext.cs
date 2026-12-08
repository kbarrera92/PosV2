using Microsoft.EntityFrameworkCore;
using Pos.Persistence;

namespace Pos.Audit;

public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options)
    : ModuleDbContext(options, Schema), IModuleSchema
{
    /// <summary>Creates the monthly partitions that are missing; safe to run at any time.</summary>
    public const string EnsurePartitionsSql = "SELECT audit.ensure_partitions()";

    public static string Schema => "audit";

    public DbSet<AuditEntry> Entries => Set<AuditEntry>();

    public DbSet<AuditAnchor> Anchors => Set<AuditAnchor>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Partitioning is beyond the model: the migration creates the table by hand.
        modelBuilder.Entity<AuditEntry>(entry =>
        {
            entry.ToTable("entry");
            entry.HasKey(e => new { e.BusinessDate, e.Id });
            entry.Property(e => e.Id).ValueGeneratedNever();
            entry.Property(e => e.Before).HasColumnType("jsonb");
            entry.Property(e => e.After).HasColumnType("jsonb");
            entry.HasIndex(e => new { e.NodeId, e.Seq });
        });

        modelBuilder.Entity<AuditAnchor>(anchor =>
        {
            anchor.ToTable("anchor");
            anchor.HasKey(a => a.NodeId);
            anchor.Property(a => a.NodeId).ValueGeneratedNever();
        });
    }
}
