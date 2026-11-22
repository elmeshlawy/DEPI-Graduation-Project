using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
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

            // Concurrency token: prevents double reservation
            builder.Property(l => l.RowVersion).IsRowVersion();

            // Check constraints
            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Listing_Price", "[Price] IS NULL OR [Price] > 0");
                t.HasCheckConstraint("CK_Listing_CashTopUp", "[CashTopUp] >= 0");
            });

            // Global soft-delete query filter
            builder.HasQueryFilter(l => !l.IsDeleted);

            // Indexes
            builder.HasIndex(l => new { l.Status, l.CategoryId, l.CreatedAt, l.ListingType, l.Governorate });
            builder.HasIndex(l => l.OwnerId);

            // Relationships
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
