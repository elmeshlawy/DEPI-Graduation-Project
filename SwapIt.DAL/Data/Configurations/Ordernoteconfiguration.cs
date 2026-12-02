using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for OrderNote.
    /// Cascades deletion with Order (notes are children of order record),
    /// but restricts Admin deletion to preserve author identity.
    /// </summary>
    public class OrderNoteConfiguration : IEntityTypeConfiguration<OrderNote>
    {
        public void Configure(EntityTypeBuilder<OrderNote> builder)
        {
            builder.HasKey(n => n.Id);

            builder.Property(n => n.Text).IsRequired().HasMaxLength(1000);

            // Cascade delete with parent order: removing an order removes its internal note entries
            builder.HasOne(n => n.Order)
                   .WithMany(o => o.OrderNotes)
                   .HasForeignKey(n => n.OrderId)
                   .OnDelete(DeleteBehavior.Cascade);

            // Restrict admin deletion: preserves author audit trail
            builder.HasOne(n => n.Admin)
                   .WithMany()
                   .HasForeignKey(n => n.AdminId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Chronological notes timeline query index
            builder.HasIndex(n => new { n.OrderId, n.CreatedAt });
        }
    }
}
