using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for singleton FeeSettings (BR-08).
    /// Uses ValueGeneratedNever to ensure only row Id = 1 exists.
    /// Check constraints enforce positive monetary fees and commission percentage between 0 and 100.
    /// </summary>
    public class FeeSettingsConfiguration : IEntityTypeConfiguration<FeeSettings>
    {
        public void Configure(EntityTypeBuilder<FeeSettings> builder)
        {
            builder.HasKey(f => f.Id);

            // Single configuration row pattern: prevents autoincrement ID generation
            builder.Property(f => f.Id).ValueGeneratedNever();

            builder.Property(f => f.SwapFeePerParty).HasColumnType("decimal(18,2)");
            builder.Property(f => f.SaleCommissionPercent).HasColumnType("decimal(18,2)");
            builder.Property(f => f.ShippingFee).HasColumnType("decimal(18,2)");

            // Database-level check constraints to guarantee business integrity
            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_FeeSettings_SwapFee", "[SwapFeePerParty] >= 0");
                t.HasCheckConstraint("CK_FeeSettings_Commission", "[SaleCommissionPercent] BETWEEN 0 AND 100");
                t.HasCheckConstraint("CK_FeeSettings_Shipping", "[ShippingFee] >= 0");
            });

            builder.HasOne(f => f.UpdatedByUser)
                   .WithMany(u => u.FeeSettings)
                   .HasForeignKey(f => f.UpdatedByUserID)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
