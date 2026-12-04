using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Swap;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface ISwapService
    {
        Task<Result<ProposeSwapContextDto>> GetProposalContextAsync(Guid targetListingId, Guid proposerId, CancellationToken ct = default);
        Task<Result<Guid>> ProposeSwapAsync(SubmitSwapProposalDto dto, Guid proposerId, CancellationToken ct = default);
        Task<Result<SwapProposalsSummaryDto>> GetProposalsSummaryAsync(Guid userId, CancellationToken ct = default);
        Task<Result<SwapProposalDetailsDto>> GetProposalDetailsAsync(Guid proposalId, Guid userId, CancellationToken ct = default);
        Task<Result<Guid>> AcceptProposalAsync(Guid proposalId, Guid ownerId, CancellationToken ct = default);
        Task<Result> RejectProposalAsync(Guid proposalId, Guid ownerId, string? reason, CancellationToken ct = default);
        Task<Result> CancelProposalAsync(Guid proposalId, Guid proposerId, CancellationToken ct = default);
    }
}
