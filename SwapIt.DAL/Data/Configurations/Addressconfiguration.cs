using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for Address.
    /// Uses Restrict delete behavior to preserve addresses associated with historical orders.
    /// Indexes UserId for fast lookup of a user's address book during checkout.
    /// </summary>
    public class AddressConfiguration : IEntityTypeConfiguration<Address>
    {
        public void Configure(EntityTypeBuilder<Address> builder)
        {
            builder.HasKey(a => a.Id);

            builder.Property(a => a.Label).IsRequired().HasMaxLength(50);
            builder.Property(a => a.Governorate).IsRequired().HasMaxLength(50);
            builder.Property(a => a.City).IsRequired().HasMaxLength(50);
            builder.Property(a => a.Street).IsRequired().HasMaxLength(200);
            builder.Property(a => a.PhoneNumber).IsRequired().HasMaxLength(20);

            // Restrict: Deleting a user must not cascade delete addresses referenced by orders
            builder.HasOne(a => a.User)
                   .WithMany(u => u.Addresses)
                   .HasForeignKey(a => a.UserId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Fast index lookup for user's address book
            builder.HasIndex(a => a.UserId);
        }
    }
}
