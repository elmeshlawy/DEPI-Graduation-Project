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
    /// Category repository implementation.
    /// Manages taxonomy lookups, active category queries, and listing count aggregations.
    /// </summary>
    public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
    {
        public CategoryRepository(AppDbContext context) : base(context) { }

        public async Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .Where(c => c.IsActive)
                             .OrderBy(c => c.Name)
                             .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<(Category Category, int ListingCount)>> GetCategoriesWithListingCountAsync(CancellationToken ct = default)
        {
            var categories = await _set.AsNoTracking()
                                       .OrderBy(c => c.Name)
                                       .Include(c => c.Listings)
                                       .ToListAsync(ct);

            // Compute active non-deleted listing count per category for catalog navigation pills
            return categories.Select(c => (c, c.Listings.Count(l => !l.IsDeleted))).ToList();
        }

        public async Task<int> GetListingCountAsync(Guid categoryId, CancellationToken ct = default)
        {
            return await _context.Listings.AsNoTracking()
                                          .CountAsync(l => l.CategoryId == categoryId, ct);
        }

        public async Task<bool> HasListingsAsync(Guid categoryId, CancellationToken ct = default)
        {
            return await _context.Listings.AsNoTracking()
                                          .AnyAsync(l => l.CategoryId == categoryId, ct);
        }

        public async Task<bool> IsNameUniqueAsync(string name, Guid? excludeId = null, CancellationToken ct = default)
        {
            var trimmed = name.Trim();
            // Case-insensitive uniqueness check, allowing existing category to keep its current name during edits
            return !await _set.AsNoTracking()
                              .AnyAsync(c => c.Name == trimmed && (!excludeId.HasValue || c.Id != excludeId.Value), ct);
        }
    }
}
