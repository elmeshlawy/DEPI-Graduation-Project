using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for managing user favorite listing bookmarks.
    /// Methods enforce userId parameter to guarantee IDOR isolation.
    /// </summary>
    public interface IFavoriteRepository : IGenericRepository<Favorite>
    {
        /// <summary>Retrieves paginated active listings favorited by the specified user (IDOR protected).</summary>
        Task<(IReadOnlyList<Listing> Items, int TotalCount)> GetUserFavoritesPagedAsync(Guid userId, int page, int pageSize, CancellationToken ct = default);
        /// <summary>Checks whether a specific listing has been favorited by the user.</summary>
        Task<bool> IsFavoriteAsync(Guid userId, Guid listingId, CancellationToken ct = default);
        /// <summary>Toggles a bookmark: adds favorite if not existing, removes if already present. Returns new state.</summary>
        Task<bool> ToggleFavoriteAsync(Guid userId, Guid listingId, CancellationToken ct = default);
        /// <summary>Retrieves all listing IDs favorited by the user (used for fast in-memory heart icon matching on index pages).</summary>
        Task<IReadOnlyList<Guid>> GetUserFavoriteListingIdsAsync(Guid userId, CancellationToken ct = default);
    }
}
