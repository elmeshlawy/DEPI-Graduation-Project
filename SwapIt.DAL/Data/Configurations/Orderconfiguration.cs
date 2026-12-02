using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for Order (BR-02, BR-04, BR-07, BR-08, BR-09, BR-10, BR-11, BR-13).
    /// Enforces unique order numbers, RowVersion concurrency tokens, monetary precision for fee snapshots,
    /// composite index for dashboard filtering, and Restrict delete behaviors on all relations.
    /// </summary>
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.HasKey(o => o.Id);

            builder.Property(o => o.OrderNumber).IsRequired().HasMaxLength(30);
            // Unique index guarantees order tracking numbers never collide
            builder.HasIndex(o => o.OrderNumber).IsUnique();

            // RowVersion concurrency token: prevents race conditions during status machine transitions (BR-11)
            builder.Property(o => o.RowVersion).IsRowVersion();

            // Money & snapshot precision: stores immutable snapshot of fees and amounts (BR-08)
            builder.Property(o => o.ItemPrice).HasColumnType("decimal(18,2)");
            builder.Property(o => o.CommissionPercent).HasColumnType("decimal(18,2)");
            builder.Property(o => o.CommissionAmount).HasColumnType("decimal(18,2)");
            builder.Property(o => o.ShippingFee).HasColumnType("decimal(18,2)");
            builder.Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");
            builder.Property(o => o.CashTopUp).HasColumnType("decimal(18,2)");

            // Address snapshot strings: preserves physical address at checkout time (BR-17)
            builder.Property(o => o.DeliveryAddressLabel).HasMaxLength(50);
            builder.Property(o => o.DeliveryStreet).HasMaxLength(200);
            builder.Property(o => o.DeliveryCity).HasMaxLength(50);
            builder.Property(o => o.DeliveryGovernorate).HasMaxLength(50);
            builder.Property(o => o.DeliveryPhoneNumber).HasMaxLength(20);

            // Logistics strings
            builder.Property(o => o.CourierName).HasMaxLength(60);
            builder.Property(o => o.TrackingNumber).HasMaxLength(60);

            builder.Property(o => o.CancelReason).HasMaxLength(300);
            builder.Property(o => o.ProblemNote).HasMaxLength(500);
            builder.Property(o => o.InternalNote).HasMaxLength(500);

            // Composite index for fast order lookup by status, type, and date in user/admin dashboards
            builder.HasIndex(o => new { o.Status, o.Type, o.CreatedAt });

            // Relationships: Restrict deletion to ensure order audit and financial integrity
            builder.HasOne(o => o.SwapProposal)
                   .WithOne()
                   .HasForeignKey<Order>(o => o.SwapProposalId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.CancelledByUser)
                   .WithMany()
                   .HasForeignKey(o => o.CancelledByUserId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
