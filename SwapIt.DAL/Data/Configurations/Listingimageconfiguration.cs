using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class ListingImageConfiguration : IEntityTypeConfiguration<ListingImage>
    {
        public void Configure(EntityTypeBuilder<ListingImage> builder)
        {
            builder.HasKey(i => i.Id);

            builder.Property(i => i.ImagePath).IsRequired().HasMaxLength(300);

            builder.HasOne(i => i.Listing)
                   .WithMany(l => l.ListingImages)
                   .HasForeignKey(i => i.ListingId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(i => i.ListingId);
        }
    }
}
