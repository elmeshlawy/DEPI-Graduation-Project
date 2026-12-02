using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for Favorite bookmarks.
    /// Composite primary key (UserId, ListingId) ensures a user cannot favorite the same listing twice.
    /// Index on ListingId accelerates count lookups (e.g. how many users favorited this item).
    /// </summary>
    public class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
    {
        public void Configure(EntityTypeBuilder<Favorite> builder)
        {
            // Composite Primary Key guarantees UserId + ListingId uniqueness
            builder.HasKey(f => new { f.UserId, f.ListingId });

            // Restrict: Deleting a user or listing preserves bookmark integrity without accidental cascade cascades
            builder.HasOne(f => f.User)
                   .WithMany(u => u.Favorites)
                   .HasForeignKey(f => f.UserId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(f => f.Listing)
                   .WithMany(l => l.Favorites)
                   .HasForeignKey(f => f.ListingId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Index for querying all users who favorited a specific listing
            builder.HasIndex(f => f.ListingId);
        }
    }
}
