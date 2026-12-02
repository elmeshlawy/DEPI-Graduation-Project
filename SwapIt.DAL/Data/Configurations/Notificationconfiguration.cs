using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for Notification.
    /// Composite index (UserId, IsRead) optimizes navbar unread count queries.
    /// Index on CreatedAt optimizes reverse-chronological notification list rendering.
    /// </summary>
    public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.HasKey(n => n.Id);

            builder.Property(n => n.Title).IsRequired().HasMaxLength(100);
            builder.Property(n => n.Message).IsRequired().HasMaxLength(300);
            builder.Property(n => n.RelatedEntityType).HasMaxLength(50);
            builder.Property(n => n.IsRead).HasDefaultValue(false);

            // Restrict: Deleting user should not cascade delete notifications during user deletion
            builder.HasOne(n => n.User)
                   .WithMany(u => u.Notifications)
                   .HasForeignKey(n => n.UserId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Composite index: critical for instant navbar unread notification badge calculation
            builder.HasIndex(n => new { n.UserId, n.IsRead });
            // Index for chronological inbox sorting
            builder.HasIndex(n => n.CreatedAt);
        }
    }
}
