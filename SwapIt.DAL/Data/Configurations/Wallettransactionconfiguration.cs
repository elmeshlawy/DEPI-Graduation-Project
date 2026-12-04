using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class WalletTransactionConfiguration : IEntityTypeConfiguration<WalletTransaction>
    {
        public void Configure(EntityTypeBuilder<WalletTransaction> builder)
        {
            builder.HasKey(t => t.Id);

            builder.Property(t => t.Amount).HasColumnType("decimal(18,2)");
            builder.Property(t => t.BalanceAfter).HasColumnType("decimal(18,2)");
            builder.Property(t => t.Reference).IsRequired().HasMaxLength(64);
            builder.Property(t => t.IdempotencyKey).HasMaxLength(200);
            builder.Property(t => t.CardBrand).HasMaxLength(30);
            builder.Property(t => t.CardLast4).HasMaxLength(4);
            builder.Property(t => t.Description).HasMaxLength(300);

            builder.HasIndex(t => t.Reference).IsUnique();
            builder.HasIndex(t => new { t.WalletId, t.CreatedAt });
            builder.HasIndex(t => new { t.WalletId, t.IdempotencyKey })
                   .IsUnique()
                   .HasFilter("[IdempotencyKey] IS NOT NULL");
            builder.HasIndex(t => new { t.WalletId, t.OrderId, t.Type })
                   .IsUnique()
                   .HasFilter("[OrderId] IS NOT NULL");

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_WalletTransaction_Amount", "[Amount] > 0");
                t.HasCheckConstraint("CK_WalletTransaction_BalanceAfter", "[BalanceAfter] >= 0");
            });

            builder.HasOne(t => t.Wallet)
                   .WithMany(w => w.Transactions)
                   .HasForeignKey(t => t.WalletId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.Order)
                   .WithMany()
                   .HasForeignKey(t => t.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
