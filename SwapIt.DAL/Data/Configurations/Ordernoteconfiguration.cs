using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class OrderNoteConfiguration : IEntityTypeConfiguration<OrderNote>
    {
        public void Configure(EntityTypeBuilder<OrderNote> builder)
        {
            builder.HasKey(n => n.Id);

            builder.Property(n => n.Text).IsRequired().HasMaxLength(1000);

            builder.HasOne(n => n.Order)
                   .WithMany(o => o.OrderNotes)
                   .HasForeignKey(n => n.OrderId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(n => n.Admin)
                   .WithMany()
                   .HasForeignKey(n => n.AdminId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(n => new { n.OrderId, n.CreatedAt });
        }
    }
}
