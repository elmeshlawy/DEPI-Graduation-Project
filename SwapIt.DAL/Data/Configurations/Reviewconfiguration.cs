using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for Review (BR-11, BR-17).
    /// Check constraint validates rating score (1-5).
    /// Composite unique index on (OrderId, ReviewerId) guarantees each party can post exactly one review per order.
    /// </summary>
    public class ReviewConfiguration : IEntityTypeConfiguration<Review>
    {
        public void Configure(EntityTypeBuilder<Review> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.Comment).HasMaxLength(1000);

            // Check constraint enforces valid star range (1 to 5) at database engine level
            builder.ToTable(t => t.HasCheckConstraint("CK_Review_Rating", "[Rating] BETWEEN 1 AND 5"));

            // Relationships: Restrict deletion to preserve public reputation scores
            builder.HasOne(r => r.Order)
                   .WithMany(o => o.Reviews)
                   .HasForeignKey(r => r.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.Reviewer)
                   .WithMany(u => u.ReviewsGiven)
                   .HasForeignKey(r => r.ReviewerId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.ReviewedUser)
                   .WithMany(u => u.ReviewsReceived)
                   .HasForeignKey(r => r.ReviewedUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            // One review per reviewer per order: prevents duplicate reviews on the same transaction
            builder.HasIndex(r => new { r.OrderId, r.ReviewerId }).IsUnique();
            // Index for calculating average user rating score
            builder.HasIndex(r => r.ReviewedUserId);
        }
    }
}
