using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface IFavoriteRepository : IGenericRepository<Favorite>
    {
        // IDOR protected
        Task<(IReadOnlyList<Listing> Items, int TotalCount)> GetUserFavoritesPagedAsync(Guid userId, int page, int pageSize, CancellationToken ct = default);
        Task<bool> IsFavoriteAsync(Guid userId, Guid listingId, CancellationToken ct = default);
        Task<bool> ToggleFavoriteAsync(Guid userId, Guid listingId, CancellationToken ct = default);
        Task<IReadOnlyList<Guid>> GetUserFavoriteListingIdsAsync(Guid userId, CancellationToken ct = default);
    }
}
