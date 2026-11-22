using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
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

            builder.HasOne(a => a.AdminUser)
                   .WithMany(u => u.AuditLogs)
                   .HasForeignKey(a => a.AdminUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(a => a.CreatedAt);
            builder.HasIndex(a => a.AdminUserId);
        }
    }
}
