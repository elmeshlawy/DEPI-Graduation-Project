using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface ISwapOrderRepository : IGenericRepository<Order>
    {
        // IDOR protected methods
        Task<Order?> GetSwapOrderDetailsAsync(Guid orderId, Guid userId, CancellationToken ct = default);
        Task<Order?> GetSwapOrderForConfirmationAsync(Guid orderId, Guid userId, bool track = true, CancellationToken ct = default);
        Task<Order?> GetSwapOrderByProposalIdAsync(Guid proposalId, Guid userId, CancellationToken ct = default);
        Task<IReadOnlyList<Order>> GetUserSwapOrdersAsync(Guid userId, OrderStatus? status = null, CancellationToken ct = default);
    }
}
