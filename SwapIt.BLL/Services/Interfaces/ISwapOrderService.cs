using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Swap;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface ISwapOrderService
    {
        Task<Result<SwapOrderConfirmContextDto>> GetSwapOrderConfirmContextAsync(Guid orderId, Guid userId, CancellationToken ct = default);
        Task<Result<SwapOrderConfirmContextDto>> GetSwapOrderConfirmContextByProposalAsync(Guid proposalId, Guid userId, CancellationToken ct = default);
        Task<Result> ConfirmSwapOrderDetailsAsync(ConfirmSwapOrderDto dto, Guid userId, CancellationToken ct = default);
        Task<Result<SwapOrderDetailsDto>> GetSwapOrderDetailsAsync(Guid orderId, Guid userId, CancellationToken ct = default);
        Task<Result> ConfirmSwapReceiptAsync(Guid orderId, Guid userId, CancellationToken ct = default);
        Task<Result> RecordLateSwapReceiptAsync(Guid orderId, Guid userId, CancellationToken ct = default);
        Task<Result> CancelSwapOrderAsync(Guid orderId, Guid userId, string? reason, CancellationToken ct = default);
    }
}
