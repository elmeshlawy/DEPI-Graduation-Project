using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class FeeSettingsConfiguration : IEntityTypeConfiguration<FeeSettings>
    {
        public void Configure(EntityTypeBuilder<FeeSettings> builder)
        {
            builder.HasKey(f => f.Id);

            // Single configuration row
            builder.Property(f => f.Id).ValueGeneratedNever();

            builder.Property(f => f.SwapFeePerParty).HasColumnType("decimal(18,2)");
            builder.Property(f => f.SaleCommissionPercent).HasColumnType("decimal(18,2)");
            builder.Property(f => f.ShippingFee).HasColumnType("decimal(18,2)");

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
