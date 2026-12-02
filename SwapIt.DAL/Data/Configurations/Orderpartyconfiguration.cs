using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for OrderParty (BR-05, BR-08, BR-09, BR-10, BR-17).
    /// Stores per-party address and fee snapshots.
    /// Composite unique index (OrderId, UserId) guarantees a user participates at most once per order (BR-05).
    /// </summary>
    public class OrderPartyConfiguration : IEntityTypeConfiguration<OrderParty>
    {
        public void Configure(EntityTypeBuilder<OrderParty> builder)
        {
            builder.HasKey(p => p.Id);

            // Address Snapshot: fixed length limits protecting database storage (BR-17)
            builder.Property(p => p.AddressLabel).HasMaxLength(50);
            builder.Property(p => p.Governorate).HasMaxLength(50);
            builder.Property(p => p.City).HasMaxLength(50);
            builder.Property(p => p.Street).HasMaxLength(200);
            builder.Property(p => p.PhoneNumber).HasMaxLength(20);

            // Fee snapshot precision: preserves exact financial amounts (BR-08)
            builder.Property(p => p.PlatformFee).HasColumnType("decimal(18,2)");
            builder.Property(p => p.ShippingFee).HasColumnType("decimal(18,2)");
            builder.Property(p => p.AmountToPay).HasColumnType("decimal(18,2)");
            builder.Property(p => p.AmountToReceive).HasColumnType("decimal(18,2)");

            // Relationships: Restrict deletion to preserve transaction history
            builder.HasOne(p => p.Order)
                   .WithMany(o => o.OrderParties)
                   .HasForeignKey(p => p.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.User)
                   .WithMany(u => u.OrdersParties)
                   .HasForeignKey(p => p.UserId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Unique party per order: guarantees no user can play multiple roles on the same order (BR-05)
            builder.HasIndex(p => new { p.OrderId, p.UserId }).IsUnique();
            builder.HasIndex(p => p.UserId);
        }
    }
}
