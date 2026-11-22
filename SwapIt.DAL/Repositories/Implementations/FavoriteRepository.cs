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
    public class FavoriteRepository : GenericRepository<Favorite>, IFavoriteRepository
    {
        public FavoriteRepository(AppDbContext context) : base(context) { }

        public async Task<(IReadOnlyList<Listing> Items, int TotalCount)> GetUserFavoritesPagedAsync(Guid userId, int page, int pageSize, CancellationToken ct = default)
        {
            // IDOR Protection: strictly by userId
            var q = _context.Favorites.AsNoTracking()
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => f.Listing!);

            q = q.Where(l => l != null && !l.IsDeleted);

            var total = await q.CountAsync(ct);
            var items = await q.Skip((Math.Max(1, page) - 1) * pageSize)
                               .Take(pageSize)
                               .Include(l => l.ListingImages.OrderBy(i => i.SortOrder))
                               .Include(l => l.Category)
                               .ToListAsync(ct);

            return (items, total);
        }

        public async Task<bool> IsFavoriteAsync(Guid userId, Guid listingId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .AnyAsync(f => f.UserId == userId && f.ListingId == listingId, ct);
        }

        public async Task<bool> ToggleFavoriteAsync(Guid userId, Guid listingId, CancellationToken ct = default)
        {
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
