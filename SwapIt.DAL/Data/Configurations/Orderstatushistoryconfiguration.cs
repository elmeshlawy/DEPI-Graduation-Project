using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for OrderStatusHistory (BR-11, BR-12).
    /// Enforces string length on status notes and indexes (OrderId, ChangedAt)
    /// to provide fast, chronological timeline retrieval on order detail pages.
    /// </summary>
    public class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
    {
        public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
        {
            builder.HasKey(h => h.Id);

            builder.Property(h => h.Note).HasMaxLength(300);

            // Restrict: Deleting order or user must not erase state transition audit records
            builder.HasOne(h => h.Order)
                   .WithMany(o => o.OrderStatusHistories)
                   .HasForeignKey(h => h.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(h => h.ChangedByUser)
                   .WithMany()
                   .HasForeignKey(h => h.ChangedByUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Chronological timeline composite index for rendering order progression history
            builder.HasIndex(h => new { h.OrderId, h.ChangedAt });
        }
    }
}
