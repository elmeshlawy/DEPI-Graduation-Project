using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract specialized for barter Swap orders (BR-07, BR-10, BR-11).
    /// All methods require userId to enforce IDOR protection so only trade participants can access or confirm orders.
    /// </summary>
    public interface ISwapOrderRepository : IGenericRepository<Order>
    {
        void MarkConfirmationChanged(Order order);

        /// <summary>Retrieves swap order details only if the user is a participant (Owner or Proposer) (IDOR protected).</summary>
        Task<Order?> GetSwapOrderDetailsAsync(Guid orderId, Guid userId, CancellationToken ct = default);
        /// <summary>Retrieves tracked swap order for confirming delivery details or item receipt (IDOR protected).</summary>
        Task<Order?> GetSwapOrderForConfirmationAsync(Guid orderId, Guid userId, bool track = true, CancellationToken ct = default);
        /// <summary>Retrieves swap order spawned from an accepted proposal only if the user participated (IDOR protected, BR-07).</summary>
        Task<Order?> GetSwapOrderByProposalIdAsync(Guid proposalId, Guid userId, CancellationToken ct = default);
        /// <summary>Retrieves all swap orders in which the specified user participates, with optional status filter (IDOR protected).</summary>
        Task<IReadOnlyList<Order>> GetUserSwapOrdersAsync(Guid userId, OrderStatus? status = null, CancellationToken ct = default);
    }
}
