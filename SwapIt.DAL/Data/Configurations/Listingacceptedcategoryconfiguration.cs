using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for ListingAcceptedCategory join table (BR-01, BR-06).
    /// Cascades delete from Listing (removing accepted category links when listing is hard-deleted),
    /// but restricts Category deletion to avoid orphaned records if a category has active links.
    /// </summary>
    public class ListingAcceptedCategoryConfiguration : IEntityTypeConfiguration<ListingAcceptedCategory>
    {
        public void Configure(EntityTypeBuilder<ListingAcceptedCategory> builder)
        {
            // Composite Primary Key guarantees a listing doesn't link the same category twice
            builder.HasKey(x => new { x.ListingId, x.CategoryId });

            // Cascade on listing deletion: if listing is deleted, remove its category preferences
            builder.HasOne(x => x.Listing)
                   .WithMany(l => l.ListingAcceptedCategories)
                   .HasForeignKey(x => x.ListingId)
                   .OnDelete(DeleteBehavior.Cascade);

            // Restrict on category: cannot delete a category while active listings accept it
            builder.HasOne(x => x.Category)
                   .WithMany(c => c.ListingAcceptedCategories)
                   .HasForeignKey(x => x.CategoryId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Index on CategoryId for reverse queries ("find all listings that accept category X")
            builder.HasIndex(x => x.CategoryId);
        }
    }
}
