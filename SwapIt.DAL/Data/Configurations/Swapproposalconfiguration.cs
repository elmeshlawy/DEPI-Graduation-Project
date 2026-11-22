using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class SwapProposalConfiguration : IEntityTypeConfiguration<SwapProposal>
    {
        public void Configure(EntityTypeBuilder<SwapProposal> builder)
        {
            builder.HasKey(p => p.Id);

            builder.Property(p => p.Message).HasMaxLength(500);
            builder.Property(p => p.ResponseReason).HasMaxLength(300);
            builder.Property(p => p.CashTopUpAtProposal).HasColumnType("decimal(18,2)").HasDefaultValue(0m);

            // Relationships
            builder.HasOne(p => p.TargetListing)
                   .WithMany(l => l.SwapProposals)
                   .HasForeignKey(p => p.TargetListingId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.OfferedListing)
                   .WithMany()
                   .HasForeignKey(p => p.OfferedListingId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.Proposer)
                   .WithMany(u => u.SwapProposals)
                   .HasForeignKey(p => p.ProposerId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Unique pending proposal for pair (TargetListing, OfferedListing)
            builder.HasIndex(p => new { p.TargetListingId, p.OfferedListingId })
                   .IsUnique()
                   .HasFilter("[Status] = 'Pending'");

            builder.HasIndex(p => p.ProposerId);
            builder.HasIndex(p => p.OfferedListingId);
        }
    }
}
