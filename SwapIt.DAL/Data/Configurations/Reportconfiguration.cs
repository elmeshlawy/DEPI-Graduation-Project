using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for Report (BR-16).
    /// Composite unique index on (ReporterId, TargetType, TargetId) prevents the same user
    /// from submitting duplicate reports against the same target entity.
    /// </summary>
    public class ReportConfiguration : IEntityTypeConfiguration<Report>
    {
        public void Configure(EntityTypeBuilder<Report> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.Reason).IsRequired().HasMaxLength(500);
            builder.Property(r => r.Description).HasMaxLength(1000);
            builder.Property(r => r.AdminNote).HasMaxLength(1000);

            // Restrict: Deleting user accounts does not delete moderation records
            builder.HasOne(r => r.Reporter)
                   .WithMany(u => u.Reports)
                   .HasForeignKey(r => r.ReporterId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.ReviewedByUser)
                   .WithMany()
                   .HasForeignKey(r => r.ReviewedByUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Unique index prevents duplicate reports on the same target by the same reporter
            builder.HasIndex(r => new { r.ReporterId, r.TargetType, r.TargetId }).IsUnique();
        }
    }
}
