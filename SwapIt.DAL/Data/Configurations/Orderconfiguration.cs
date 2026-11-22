using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.HasKey(o => o.Id);

            builder.Property(o => o.OrderNumber).IsRequired().HasMaxLength(30);
            builder.HasIndex(o => o.OrderNumber).IsUnique();

            // RowVersion concurrency token
            builder.Property(o => o.RowVersion).IsRowVersion();

            // Money & snapshot precision
            builder.Property(o => o.ItemPrice).HasColumnType("decimal(18,2)");
            builder.Property(o => o.CommissionPercent).HasColumnType("decimal(18,2)");
            builder.Property(o => o.CommissionAmount).HasColumnType("decimal(18,2)");
            builder.Property(o => o.ShippingFee).HasColumnType("decimal(18,2)");
            builder.Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");
            builder.Property(o => o.CashTopUp).HasColumnType("decimal(18,2)");

            // Address snapshot strings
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

            // Indexes
            builder.HasIndex(o => new { o.Status, o.Type, o.CreatedAt });

            // Relationships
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
