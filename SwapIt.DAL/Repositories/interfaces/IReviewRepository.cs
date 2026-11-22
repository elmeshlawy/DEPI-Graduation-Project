using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface IReviewRepository : IGenericRepository<Review>
    {
        Task<IReadOnlyList<Review>> GetReviewsForUserAsync(Guid reviewedUserId, CancellationToken ct = default);
        Task<(decimal AverageRating, int Count)> GetUserRatingStatsAsync(Guid reviewedUserId, CancellationToken ct = default);
        Task<bool> HasUserReviewedOrderAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default);
        Task<Review?> GetByOrderAndReviewerAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default);
    }
}
