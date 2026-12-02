using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for user ratings and order feedback (BR-11, BR-17).
    /// Used by public profile pages, trust score components, and post-order review flows.
    /// </summary>
    public interface IReviewRepository : IGenericRepository<Review>
    {
        /// <summary>Retrieves all public reviews received by the specified user, newest first.</summary>
        Task<IReadOnlyList<Review>> GetReviewsForUserAsync(Guid reviewedUserId, CancellationToken ct = default);
        /// <summary>Computes the average rating (1.00 to 5.00) and review count for a user (BR-17).</summary>
        Task<(decimal AverageRating, int Count)> GetUserRatingStatsAsync(Guid reviewedUserId, CancellationToken ct = default);
        /// <summary>Checks whether a reviewer has already submitted a review for a specific order.</summary>
        Task<bool> HasUserReviewedOrderAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default);
        /// <summary>Retrieves an existing review submitted by a specific user on an order, or null if not yet reviewed.</summary>
        Task<Review?> GetByOrderAndReviewerAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default);
    }
}
