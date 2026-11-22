using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
    {
        public void Configure(EntityTypeBuilder<Favorite> builder)
        {
            // Composite Primary Key guarantees UserId + ListingId uniqueness
            builder.HasKey(f => new { f.UserId, f.ListingId });

            builder.HasOne(f => f.User)
                   .WithMany(u => u.Favorites)
                   .HasForeignKey(f => f.UserId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(f => f.Listing)
                   .WithMany(l => l.Favorites)
                   .HasForeignKey(f => f.ListingId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(f => f.ListingId);
        }
    }
}
