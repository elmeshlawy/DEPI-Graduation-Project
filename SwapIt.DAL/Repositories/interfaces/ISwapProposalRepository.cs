using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for item-for-item swap proposals (BR-06, BR-07).
    /// Enforces IDOR protection by filtering proposals by sender (proposer) or recipient (target owner).
    /// </summary>
    public interface ISwapProposalRepository : IGenericRepository<SwapProposal>
    {
        /// <summary>Retrieves proposals received by the user where the user owns the target listing (IDOR protected, BR-06).</summary>
        Task<IReadOnlyList<SwapProposal>> GetReceivedProposalsAsync(Guid userId, CancellationToken ct = default);
        /// <summary>Retrieves proposals sent by the user offering their own listing (IDOR protected, BR-06).</summary>
        Task<IReadOnlyList<SwapProposal>> GetSentProposalsAsync(Guid userId, CancellationToken ct = default);
        /// <summary>Retrieves a proposal only if the user is either the proposer or the target listing owner (IDOR protected).</summary>
        Task<SwapProposal?> GetByIdAndUserAsync(Guid proposalId, Guid userId, bool track = false, CancellationToken ct = default);

        /// <summary>Checks whether an active Pending proposal already exists between target and offered listings (BR-06).</summary>
        Task<bool> HasPendingProposalAsync(Guid targetListingId, Guid offeredListingId, CancellationToken ct = default);
        /// <summary>Counts pending proposals received awaiting the user's review (for badge counts).</summary>
        Task<int> GetPendingReceivedCountAsync(Guid userId, CancellationToken ct = default);
        /// <summary>Counts pending proposals sent by the user awaiting response.</summary>
        Task<int> GetPendingSentCountAsync(Guid userId, CancellationToken ct = default);
    }
}
