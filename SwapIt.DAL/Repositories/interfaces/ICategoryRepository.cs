using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for category management and catalog taxonomy queries (BR-01).
    /// Used by listing creation forms, browse filters, and admin category management.
    /// </summary>
    public interface ICategoryRepository : IGenericRepository<Category>
    {
        /// <summary>Retrieves all active categories available for listing creation and search filtering.</summary>
        Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken ct = default);
        /// <summary>Retrieves categories paired with their active listing counts for navigation badges.</summary>
        Task<IReadOnlyList<(Category Category, int ListingCount)>> GetCategoriesWithListingCountAsync(CancellationToken ct = default);
        /// <summary>Counts active listings assigned to a specific category.</summary>
        Task<int> GetListingCountAsync(Guid categoryId, CancellationToken ct = default);
        /// <summary>Checks whether a category currently contains any listings (used to prevent safe deletion).</summary>
        Task<bool> HasListingsAsync(Guid categoryId, CancellationToken ct = default);
        /// <summary>Checks whether a category name is unique across existing categories, excluding a specified ID.</summary>
        Task<bool> IsNameUniqueAsync(string name, Guid? excludeId = null, CancellationToken ct = default);
    }
}
