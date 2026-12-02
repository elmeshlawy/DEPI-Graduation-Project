using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for SwapProposal (BR-06, BR-07, BR-10).
    /// Filtered unique index ensures only one Pending proposal can exist between any pair of listings.
    /// Restrict delete behaviors ensure completed or historical proposals remain intact.
    /// </summary>
    public class SwapProposalConfiguration : IEntityTypeConfiguration<SwapProposal>
    {
        public void Configure(EntityTypeBuilder<SwapProposal> builder)
        {
            builder.HasKey(p => p.Id);
            builder.Property(p => p.Status).IsConcurrencyToken();

            builder.Property(p => p.Message).HasMaxLength(500);
            builder.Property(p => p.ResponseReason).HasMaxLength(300);
            builder.Property(p => p.CashTopUpAtProposal).HasColumnType("decimal(18,2)").HasDefaultValue(0m);

            // Relationships: Restrict deletion to preserve trade proposal audit trail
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

            // Filtered Unique Index: prevents duplicate Pending proposals between the exact same listing pair (BR-06)
            builder.HasIndex(p => new { p.TargetListingId, p.OfferedListingId })
                   .IsUnique()
                   .HasFilter("[Status] = 'Pending'");

            // Indexes for proposer outbox and offered listing lookup
            builder.HasIndex(p => p.ProposerId);
            builder.HasIndex(p => p.OfferedListingId);
        }
    }
}
