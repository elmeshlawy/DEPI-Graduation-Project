using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for AuditLog (BR-12, BR-16).
    /// Enforces string lengths on diff snapshots and indexes CreatedAt for administrative audit queries.
    /// Uses Restrict delete behavior to guarantee that audit trails cannot be deleted with an admin user.
    /// </summary>
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.HasKey(a => a.Id);

            builder.Property(a => a.Action).IsRequired().HasMaxLength(60);
            builder.Property(a => a.EntityType).IsRequired().HasMaxLength(40);
            builder.Property(a => a.EntityId).IsRequired().HasMaxLength(50);
            builder.Property(a => a.OldValue).HasMaxLength(500);
            builder.Property(a => a.NewValue).HasMaxLength(500);
            builder.Property(a => a.Reason).HasMaxLength(500);

            // Restrict: preserve immutable audit records even if an admin account is purged
            builder.HasOne(a => a.AdminUser)
                   .WithMany(u => u.AuditLogs)
                   .HasForeignKey(a => a.AdminUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Indexes: chronological order for audit timeline and actor filtering
            builder.HasIndex(a => a.CreatedAt);
            builder.HasIndex(a => a.AdminUserId);
        }
    }
}
