using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
    {
        public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
        {
            builder.HasKey(h => h.Id);

            builder.Property(h => h.Note).HasMaxLength(300);

            builder.HasOne(h => h.Order)
                   .WithMany(o => o.OrderStatusHistories)
                   .HasForeignKey(h => h.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(h => h.ChangedByUser)
                   .WithMany()
                   .HasForeignKey(h => h.ChangedByUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(h => new { h.OrderId, h.ChangedAt });
        }
    }
}
