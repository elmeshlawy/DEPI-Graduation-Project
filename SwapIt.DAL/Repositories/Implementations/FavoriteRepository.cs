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
    /// Favorite repository implementation managing user bookmark persistence.
    /// Strictly isolates bookmark data by userId (IDOR protection) and handles toggle additions/removals.
    /// </summary>
    public class FavoriteRepository : GenericRepository<Favorite>, IFavoriteRepository
    {
        public FavoriteRepository(AppDbContext context) : base(context) { }

        public async Task<(IReadOnlyList<Listing> Items, int TotalCount)> GetUserFavoritesPagedAsync(Guid userId, int page, int pageSize, CancellationToken ct = default)
        {
            // IDOR Protection: strictly by userId; soft-deleted listings are excluded (BR-14)
            var q = _context.Favorites.AsNoTracking()
                .Where(f => f.UserId == userId && f.Listing != null && !f.Listing.IsDeleted);

            var total = await q.CountAsync(ct);

            var favorites = await q
                .Include(f => f.Listing!).ThenInclude(l => l.ListingImages.OrderBy(i => i.SortOrder))
                .Include(f => f.Listing!).ThenInclude(l => l.Category)
                .OrderByDescending(f => f.CreatedAt)
                .Skip((Math.Max(1, page) - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            IReadOnlyList<Listing> items = favorites.Select(f => f.Listing!).ToList();
            return (items, total);
        }

        public async Task<bool> IsFavoriteAsync(Guid userId, Guid listingId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .AnyAsync(f => f.UserId == userId && f.ListingId == listingId, ct);
        }

        public async Task<bool> ToggleFavoriteAsync(Guid userId, Guid listingId, CancellationToken ct = default)
        {
            // Atomically toggles favorite state: removes existing record or stages a new one
            var existing = await _set.FirstOrDefaultAsync(f => f.UserId == userId && f.ListingId == listingId, ct);
            if (existing != null)
            {
                _set.Remove(existing);
                return false;
            }
            else
            {
                await _set.AddAsync(new Favorite
                {
                    UserId = userId,
                    ListingId = listingId,
                    CreatedAt = DateTime.UtcNow
                }, ct);
                return true;
            }
        }

        public async Task<IReadOnlyList<Guid>> GetUserFavoriteListingIdsAsync(Guid userId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .Where(f => f.UserId == userId)
                             .Select(f => f.ListingId)
                             .ToListAsync(ct);
        }
    }
}
