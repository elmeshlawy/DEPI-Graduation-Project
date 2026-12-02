using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for ListingImage (BR-15).
    /// Uses Cascade delete so deleting a listing cleans up its database image records.
    /// Indexes ListingId for fast retrieval of image galleries when displaying item details.
    /// </summary>
    public class ListingImageConfiguration : IEntityTypeConfiguration<ListingImage>
    {
        public void Configure(EntityTypeBuilder<ListingImage> builder)
        {
            builder.HasKey(i => i.Id);

            builder.Property(i => i.ImagePath).IsRequired().HasMaxLength(300);

            // Cascade delete: images are strictly owned by their parent listing
            builder.HasOne(i => i.Listing)
                   .WithMany(l => l.ListingImages)
                   .HasForeignKey(i => i.ListingId)
                   .OnDelete(DeleteBehavior.Cascade);

            // Index for fetching gallery images by listing ID
            builder.HasIndex(i => i.ListingId);
        }
    }
}
