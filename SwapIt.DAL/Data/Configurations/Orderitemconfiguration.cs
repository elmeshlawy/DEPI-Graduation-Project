using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.HasKey(i => i.Id);

            builder.Property(i => i.TitleSnapshot).IsRequired().HasMaxLength(100);
            builder.Property(i => i.PriceSnapshot).HasColumnType("decimal(18,2)");
            builder.Property(i => i.CourierName).HasMaxLength(60);
            builder.Property(i => i.TrackingNumber).HasMaxLength(60);

            // Relationships (Never cascade-delete orders, items or history)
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

            // Indexes
            builder.HasIndex(i => i.ListingId)
                   .IsUnique()
                   .HasFilter("[IsActive] = 1");

            builder.HasIndex(i => i.OrderId);
            builder.HasIndex(i => i.FromUserId);
            builder.HasIndex(i => i.ToUserId);
        }
    }
}
