using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    /// <summary>
    /// Review repository implementation (BR-11, BR-17).
    /// Calculates aggregate user star ratings and checks one-review-per-order constraints.
    /// </summary>
    public class ReviewRepository : GenericRepository<Review>, IReviewRepository
    {
        public ReviewRepository(AppDbContext context) : base(context) { }

        public async Task<IReadOnlyList<Review>> GetReviewsForUserAsync(Guid reviewedUserId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .Where(r => r.ReviewedUserId == reviewedUserId)
                             .OrderByDescending(r => r.CreatedAt)
                             .Include(r => r.Reviewer)
                             .ToListAsync(ct);
        }

        public async Task<(decimal AverageRating, int Count)> GetUserRatingStatsAsync(Guid reviewedUserId, CancellationToken ct = default)
        {
            var ratings = await _set.AsNoTracking()
                                    .Where(r => r.ReviewedUserId == reviewedUserId)
                                    .Select(r => (decimal)r.Rating)
                                    .ToListAsync(ct);

            // New users with 0 reviews start with a default rating of 5.0 (0 reviews)
            if (!ratings.Any())
            {
                return (5.0m, 0);
            }

            var avg = Math.Round(ratings.Average(), 1);
            return (avg, ratings.Count);
        }

        public async Task<bool> HasUserReviewedOrderAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .AnyAsync(r => r.OrderId == orderId && r.ReviewerId == reviewerId, ct);
        }

        public async Task<Review?> GetByOrderAndReviewerAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .FirstOrDefaultAsync(r => r.OrderId == orderId && r.ReviewerId == reviewerId, ct);
        }
    }
}
