using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for Listing (BR-01, BR-02, BR-03, BR-04, BR-14).
    /// Configures RowVersion concurrency, check constraints, global soft-delete filter,
    /// composite index for high-traffic catalog search queries, and Restrict delete behaviors.
    /// </summary>
    public class ListingConfiguration : IEntityTypeConfiguration<Listing>
    {
        public void Configure(EntityTypeBuilder<Listing> builder)
        {
            builder.HasKey(l => l.Id);

            builder.Property(l => l.Title).IsRequired().HasMaxLength(100);
            builder.Property(l => l.Description).IsRequired().HasMaxLength(2000);
            builder.Property(l => l.Governorate).IsRequired().HasMaxLength(50);
            builder.Property(l => l.WantedDescription).HasMaxLength(300);

            builder.Property(l => l.Price).HasColumnType("decimal(18,2)");
            builder.Property(l => l.CashTopUp).HasColumnType("decimal(18,2)").HasDefaultValue(0m);

            // Concurrency token: prevents double reservation race conditions during checkout or swap (BR-04)
            builder.Property(l => l.RowVersion).IsRowVersion();

            // Check constraints: ensure positive price when set and non-negative cash top-up (BR-01, BR-10)
            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Listing_Price", "[Price] IS NULL OR [Price] > 0");
                t.HasCheckConstraint("CK_Listing_CashTopUp", "[CashTopUp] >= 0");
            });

            // Global soft-delete query filter: hides soft-deleted listings from all standard LINQ queries (BR-14)
            builder.HasQueryFilter(l => !l.IsDeleted);

            // Composite index matching the most frequent catalog browse/search filter combination (BR-03)
            builder.HasIndex(l => new { l.Status, l.CategoryId, l.CreatedAt, l.ListingType, l.Governorate });
            // Index on OwnerId for efficient loading of "My Listings"
            builder.HasIndex(l => l.OwnerId);

            // Relationships: Restrict deletion to protect listings from unexpected cascading deletes
            builder.HasOne(l => l.Owner)
                   .WithMany(u => u.Lists)
                   .HasForeignKey(l => l.OwnerId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(l => l.Category)
                   .WithMany(c => c.Listings)
                   .HasForeignKey(l => l.CategoryId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
