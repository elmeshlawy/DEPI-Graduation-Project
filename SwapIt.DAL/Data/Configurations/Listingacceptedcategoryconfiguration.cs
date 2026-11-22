using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class ListingAcceptedCategoryConfiguration : IEntityTypeConfiguration<ListingAcceptedCategory>
    {
        public void Configure(EntityTypeBuilder<ListingAcceptedCategory> builder)
        {
            // Composite Primary Key
            builder.HasKey(x => new { x.ListingId, x.CategoryId });

            builder.HasOne(x => x.Listing)
                   .WithMany(l => l.ListingAcceptedCategories)
                   .HasForeignKey(x => x.ListingId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Category)
                   .WithMany(c => c.ListingAcceptedCategories)
                   .HasForeignKey(x => x.CategoryId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.CategoryId);
        }
    }
}
