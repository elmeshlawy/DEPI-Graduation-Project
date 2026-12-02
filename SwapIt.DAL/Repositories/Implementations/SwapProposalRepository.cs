using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    /// <summary>
    /// Repository implementing barter swap proposal persistence and queries (BR-06, BR-07).
    /// Enforces IDOR protection by distinguishing received proposals (target owner) from sent proposals (proposer).
    /// </summary>
    public class SwapProposalRepository : GenericRepository<SwapProposal>, ISwapProposalRepository
    {
        public SwapProposalRepository(AppDbContext context) : base(context) { }

        public async Task<IReadOnlyList<SwapProposal>> GetReceivedProposalsAsync(Guid userId, CancellationToken ct = default)
        {
            // IDOR Protection: Only return proposals where target listing is owned by current user (BR-06)
            return await _set.AsNoTracking()
                .Where(p => p.TargetListing != null && p.TargetListing.OwnerId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Include(p => p.TargetListing)
                    .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                .Include(p => p.OfferedListing)
                    .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                .Include(p => p.Proposer)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<SwapProposal>> GetSentProposalsAsync(Guid userId, CancellationToken ct = default)
        {
            // IDOR Protection: Only return proposals authored by current user (BR-06)
            return await _set.AsNoTracking()
                .Where(p => p.ProposerId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Include(p => p.TargetListing)
                    .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                .Include(p => p.TargetListing)
                    .ThenInclude(l => l!.Owner)
                .Include(p => p.OfferedListing)
                    .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                .ToListAsync(ct);
        }

        public async Task<SwapProposal?> GetByIdAndUserAsync(Guid proposalId, Guid userId, bool track = false, CancellationToken ct = default)
        {
            // IDOR Protection: User must be either Proposer or TargetListing Owner; prevents unauthorized snooping
            var q = track ? _set : _set.AsNoTracking();

            return await q.Include(p => p.TargetListing)
                              .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                          .Include(p => p.TargetListing)
                              .ThenInclude(l => l!.Owner)
                          .Include(p => p.OfferedListing)
                              .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                          .Include(p => p.Proposer)
                          .FirstOrDefaultAsync(p => p.Id == proposalId &&
                                                    (p.ProposerId == userId || (p.TargetListing != null && p.TargetListing.OwnerId == userId)), ct);
        }

        public async Task<bool> HasPendingProposalAsync(Guid targetListingId, Guid offeredListingId, CancellationToken ct = default)
        {
            // Checks for an existing Pending proposal between this exact listing pair (BR-06)
            return await _set.AsNoTracking()
                .AnyAsync(p => p.TargetListingId == targetListingId &&
                               p.OfferedListingId == offeredListingId &&
                               p.Status == ProposalStatus.Pending, ct);
        }

        public async Task<int> GetPendingReceivedCountAsync(Guid userId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                .CountAsync(p => p.TargetListing != null && p.TargetListing.OwnerId == userId && p.Status == ProposalStatus.Pending, ct);
        }

        public async Task<int> GetPendingSentCountAsync(Guid userId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                .CountAsync(p => p.ProposerId == userId && p.Status == ProposalStatus.Pending, ct);
        }
    }
}
