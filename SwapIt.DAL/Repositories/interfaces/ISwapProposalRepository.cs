using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface ISwapProposalRepository : IGenericRepository<SwapProposal>
    {
        // IDOR protected
        Task<IReadOnlyList<SwapProposal>> GetReceivedProposalsAsync(Guid userId, CancellationToken ct = default);
        Task<IReadOnlyList<SwapProposal>> GetSentProposalsAsync(Guid userId, CancellationToken ct = default);
        Task<SwapProposal?> GetByIdAndUserAsync(Guid proposalId, Guid userId, bool track = false, CancellationToken ct = default);

        Task<bool> HasPendingProposalAsync(Guid targetListingId, Guid offeredListingId, CancellationToken ct = default);
        Task<int> GetPendingReceivedCountAsync(Guid userId, CancellationToken ct = default);
        Task<int> GetPendingSentCountAsync(Guid userId, CancellationToken ct = default);
    }
}
