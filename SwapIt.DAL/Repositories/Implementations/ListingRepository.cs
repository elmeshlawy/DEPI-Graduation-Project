using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    /// <summary>
    /// Repository implementing listing persistence, complex catalog searches, and owner-bound queries (BR-01, BR-03, BR-14).
    /// Enforces IDOR barriers so members can only mutate their own listings, while admins can search all records via IgnoreQueryFilters.
    /// </summary>
    public class ListingRepository : GenericRepository<Listing>, IListingRepository
    {
        public ListingRepository(AppDbContext context) : base(context) { }

        public async Task<Listing?> GetDetailsAsync(Guid id, CancellationToken ct = default)
        {
            // Eager-load image gallery, category taxonomy, owner profile, and accepted trade categories
            return await _set.AsNoTracking()
                .Include(l => l.ListingImages.OrderBy(i => i.SortOrder))
                .Include(l => l.Category)
                .Include(l => l.Owner)
                .Include(l => l.ListingAcceptedCategories)
                    .ThenInclude(lac => lac.Category)
                .FirstOrDefaultAsync(l => l.Id == id, ct);
        }

        public async Task<(IReadOnlyList<Listing> Items, int TotalCount)> SearchActivePagedAsync(
            string? query,
            ListingType? listingType,
            Guid? categoryId,
            string? governorate,
            ItemCondition? condition,
            decimal? minPrice,
            decimal? maxPrice,
            string? sortBy,
            int page,
            int pageSize,
            Guid? excludeOwnerId = null,
            CancellationToken ct = default)
        {
            // Only Active listings are public and trade-eligible (BR-03)
            var q = _set.AsNoTracking().Where(l => l.Status == ListingStatus.Active);

            if (excludeOwnerId.HasValue && excludeOwnerId.Value != Guid.Empty)
            {
                q = q.Where(l => l.OwnerId != excludeOwnerId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query))
            {
                var term = query.Trim();
                q = q.Where(l => EF.Functions.Like(l.Title, $"%{term}%") || EF.Functions.Like(l.Description, $"%{term}%"));
            }

            if (listingType.HasValue)
            {
                // Listings marked 'Both' allow both Sale and Swap, so they match either filter (BR-01)
                q = q.Where(l => l.ListingType == listingType.Value || l.ListingType == ListingType.Both);
            }

            if (categoryId.HasValue && categoryId.Value != Guid.Empty)
            {
                q = q.Where(l => l.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(governorate))
            {
                var gov = governorate.Trim();
                q = q.Where(l => l.Governorate == gov);
            }

            if (condition.HasValue)
            {
                q = q.Where(l => l.Condition == condition.Value);
            }

            if (minPrice.HasValue)
            {
                q = q.Where(l => l.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                q = q.Where(l => l.Price <= maxPrice.Value);
            }

            q = sortBy switch
            {
                "price_asc" => q.OrderBy(l => l.Price),
                "price_desc" => q.OrderByDescending(l => l.Price),
                _ => q.OrderByDescending(l => l.CreatedAt)
            };

            var totalCount = await q.CountAsync(ct);
            var items = await q.Skip((Math.Max(1, page) - 1) * pageSize)
                               .Take(pageSize)
                               .Include(l => l.ListingImages.OrderBy(i => i.SortOrder))
                               .Include(l => l.Category)
                               .ToListAsync(ct);

            return (items, totalCount);
        }

        public async Task<IReadOnlyList<Listing>> GetSimilarListingsAsync(Guid listingId, Guid categoryId, int max = 4, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                .Where(l => l.Id != listingId && l.CategoryId == categoryId && l.Status == ListingStatus.Active)
                .OrderByDescending(l => l.CreatedAt)
                .Take(max)
                .Include(l => l.ListingImages.OrderBy(i => i.SortOrder))
                .Include(l => l.Category)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Listing>> GetMyListingsAsync(Guid ownerId, string? status = null, CancellationToken ct = default)
        {
            // IDOR Protection: Strictly filtered by ownerId
            var q = _set.AsNoTracking().Where(l => l.OwnerId == ownerId);

            if (!string.IsNullOrWhiteSpace(status))
            {
                q = status.Trim().ToLowerInvariant() switch
                {
                    "active" => q.Where(l => l.Status == ListingStatus.Active),
                    "reserved" => q.Where(l => l.Status == ListingStatus.Reserved),
                    "sold" => q.Where(l => l.Status == ListingStatus.Sold || l.Status == ListingStatus.Swapped),
                    "inactive" => q.Where(l => l.Status == ListingStatus.Inactive),
                    _ => q
                };
            }

            return await q.OrderByDescending(l => l.CreatedAt)
                          .Include(l => l.ListingImages.OrderBy(i => i.SortOrder))
                          .Include(l => l.Category)
                          .ToListAsync(ct);
        }

        public async Task<Listing?> GetUserListingAsync(Guid id, Guid ownerId, bool track = false, CancellationToken ct = default)
        {
            // IDOR Protection: Non-owned listing behaves like Not Found
            var q = track ? _set : _set.AsNoTracking();

            return await q.Include(l => l.ListingImages.OrderBy(i => i.SortOrder))
                          .Include(l => l.ListingAcceptedCategories)
                              .ThenInclude(lac => lac.Category)
                          .Include(l => l.Category)
                          .FirstOrDefaultAsync(l => l.Id == id && l.OwnerId == ownerId, ct);
        }

        public async Task<IReadOnlyList<Listing>> GetActiveByUserIdAsync(Guid userId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                .Where(l => l.OwnerId == userId && l.Status == ListingStatus.Active)
                .OrderByDescending(l => l.CreatedAt)
                .Include(l => l.ListingImages.OrderBy(i => i.SortOrder))
                .Include(l => l.Category)
                .ToListAsync(ct);
        }

        public async Task<(IReadOnlyList<Listing> Items, int TotalCount)> GetAdminListingsPagedAsync(
            string? search,
            Guid? categoryId,
            ListingStatus? status,
            ListingType? listingType,
            int page,
            int pageSize,
            string? governorate = null,
            Guid? ownerId = null,
            CancellationToken ct = default)
        {
            // IgnoreQueryFilters allows administrators to view soft-deleted listings (BR-14, BR-16)
            var q = _set.AsNoTracking().IgnoreQueryFilters();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                q = q.Where(l => EF.Functions.Like(l.Title, $"%{term}%") || EF.Functions.Like(l.Description, $"%{term}%"));
            }

            if (categoryId.HasValue && categoryId.Value != Guid.Empty)
            {
                q = q.Where(l => l.CategoryId == categoryId.Value);
            }

            if (status.HasValue)
            {
                q = q.Where(l => l.Status == status.Value);
            }

            if (listingType.HasValue)
            {
                q = q.Where(l => l.ListingType == listingType.Value);
            }

            if (!string.IsNullOrWhiteSpace(governorate))
            {
                q = q.Where(l => l.Governorate == governorate);
            }

            if (ownerId.HasValue && ownerId.Value != Guid.Empty)
            {
                q = q.Where(l => l.OwnerId == ownerId.Value);
            }

            var totalCount = await q.CountAsync(ct);
            var items = await q.OrderByDescending(l => l.CreatedAt)
                               .Skip((Math.Max(1, page) - 1) * pageSize)
                               .Take(pageSize)
                               .Include(l => l.ListingImages.OrderBy(i => i.SortOrder))
                               .Include(l => l.Category)
                               .Include(l => l.Owner)
                               .ToListAsync(ct);

            return (items, totalCount);
        }

        // Compatibility methods
        public Listing? GetDetails(Guid id) =>
            _set.AsNoTracking()
                .Include(l => l.ListingImages)
                .Include(l => l.Owner)
                .Include(l => l.Category)
                .FirstOrDefault(l => l.Id == id);

        public (IEnumerable<Listing> Items, int Total) GetActivePaged(Guid? categoryId, string? search, int page, int pageSize)
        {
            var res = SearchActivePagedAsync(search, null, categoryId, null, null, null, null, "newest", page, pageSize).GetAwaiter().GetResult();
            return (res.Items, res.TotalCount);
        }
    }
}
