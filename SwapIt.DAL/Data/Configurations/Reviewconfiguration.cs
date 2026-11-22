using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class ReviewConfiguration : IEntityTypeConfiguration<Review>
    {
        public void Configure(EntityTypeBuilder<Review> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.Comment).HasMaxLength(1000);

            builder.ToTable(t => t.HasCheckConstraint("CK_Review_Rating", "[Rating] BETWEEN 1 AND 5"));

            // Relationships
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

            // One review per reviewer per order (unique composite)
            builder.HasIndex(r => new { r.OrderId, r.ReviewerId }).IsUnique();
            builder.HasIndex(r => r.ReviewedUserId);
        }
    }
}
