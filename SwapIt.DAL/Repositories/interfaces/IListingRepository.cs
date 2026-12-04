using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for listings, searches, and catalog queries (BR-01, BR-02, BR-03, BR-04, BR-14).
    /// Enforces IDOR isolation on owner listing operations and provides multi-criteria catalog search.
    /// </summary>
    public interface IListingRepository : IGenericRepository<Listing>
    {
        /// <summary>Retrieves complete listing details with eager-loaded images, categories, and owner.</summary>
        Task<Listing?> GetDetailsAsync(Guid id, CancellationToken ct = default);

        /// <summary>Searches public active listings with keyword, category, price range, condition, and sort filters (BR-03).</summary>
        Task<(IReadOnlyList<Listing> Items, int TotalCount)> SearchActivePagedAsync(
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
            CancellationToken ct = default);

        /// <summary>Retrieves up to max similar active listings within the same category (excluding current item).</summary>
        Task<IReadOnlyList<Listing>> GetSimilarListingsAsync(Guid listingId, Guid categoryId, int max = 4, CancellationToken ct = default);

        /// <summary>Retrieves all listings owned by the specified user with optional status filter (IDOR protected).</summary>
        Task<IReadOnlyList<Listing>> GetMyListingsAsync(Guid ownerId, string? status = null, CancellationToken ct = default);
        /// <summary>Retrieves a listing only if owned by ownerId; returns null if unowned (IDOR protected, BR-14).</summary>
        Task<Listing?> GetUserListingAsync(Guid id, Guid ownerId, bool track = false, CancellationToken ct = default);

        /// <summary>Retrieves active listings owned by user for selection as trade offer items in swap proposals (BR-06).</summary>
        Task<IReadOnlyList<Listing>> GetActiveByUserIdAsync(Guid userId, CancellationToken ct = default);

        /// <summary>Admin search query across all listings regardless of status, including soft-deleted items (BR-16).</summary>
        Task<(IReadOnlyList<Listing> Items, int TotalCount)> GetAdminListingsPagedAsync(
            string? search,
            Guid? categoryId,
            ListingStatus? status,
            ListingType? listingType,
            int page,
            int pageSize,
            string? governorate = null,
            Guid? ownerId = null,
            CancellationToken ct = default);

        // Compatibility
        Listing? GetDetails(Guid id);
        (IEnumerable<Listing> Items, int Total) GetActivePaged(Guid? categoryId, string? search, int page, int pageSize);
    }
}
