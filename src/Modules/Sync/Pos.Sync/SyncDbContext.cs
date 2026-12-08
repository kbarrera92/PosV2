using Microsoft.EntityFrameworkCore;
using Pos.Persistence;

namespace Pos.Sync;

public sealed class SyncDbContext(DbContextOptions<SyncDbContext> options)
    : ModuleDbContext(options, Schema), IModuleSchema
{
    public static string Schema => "sync";

    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<OutboxMessage>(message =>
        {
            message.ToTable("outbox");
            message.HasKey(m => m.LocalId);
            message.Property(m => m.LocalId).UseIdentityAlwaysColumn();
            message.Property(m => m.NodeSeq);
            message.Property(m => m.SentAt);
            message.Property(m => m.Payload).HasColumnType("jsonb");

            message.HasIndex(m => m.EventId).IsUnique();
            message.HasIndex(m => m.NodeSeq).IsUnique();
            message.HasIndex(m => m.LocalId, "pending_send")
                .HasDatabaseName("ix_outbox_pending_send").HasFilter("sent_at IS NULL");
            message.HasIndex(m => m.LocalId, "pending_number")
                .HasDatabaseName("ix_outbox_pending_number").HasFilter("node_seq IS NULL");
        });
    }
}
