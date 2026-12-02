using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for OrderItem (BR-02, BR-04, BR-07, BR-08).
    /// Enforces snapshot string lengths, Restrict delete behavior on all relationships,
    /// and a critical filtered unique index preventing double-booking of any active listing.
    /// </summary>
    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.HasKey(i => i.Id);

            builder.Property(i => i.TitleSnapshot).IsRequired().HasMaxLength(100);
            builder.Property(i => i.PriceSnapshot).HasColumnType("decimal(18,2)");
            builder.Property(i => i.CourierName).HasMaxLength(60);
            builder.Property(i => i.TrackingNumber).HasMaxLength(60);

            // Relationships (Never cascade-delete orders, items, or history: preserves commercial audit)
            builder.HasOne(i => i.Order)
                   .WithMany(o => o.OrderItems)
                   .HasForeignKey(i => i.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(i => i.Listing)
                   .WithMany(l => l.OrderItems)
                   .HasForeignKey(i => i.ListingId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(i => i.FromUser)
                   .WithMany()
                   .HasForeignKey(i => i.FromUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(i => i.ToUser)
                   .WithMany()
                   .HasForeignKey(i => i.ToUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Filtered Unique Index: guarantees a listing can never be part of more than ONE active order (BR-02, BR-04)
            builder.HasIndex(i => i.ListingId)
                   .IsUnique()
                   .HasFilter("[IsActive] = 1");

            // Foreign key indexes for joining order lines by order or participant
            builder.HasIndex(i => i.OrderId);
            builder.HasIndex(i => i.FromUserId);
            builder.HasIndex(i => i.ToUserId);
        }
    }
}
