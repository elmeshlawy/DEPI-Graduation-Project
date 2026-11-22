using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface IListingRepository : IGenericRepository<Listing>
    {
        Task<Listing?> GetDetailsAsync(Guid id, CancellationToken ct = default);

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
            CancellationToken ct = default);

        Task<IReadOnlyList<Listing>> GetSimilarListingsAsync(Guid listingId, Guid categoryId, int max = 4, CancellationToken ct = default);

        // IDOR protected
        Task<IReadOnlyList<Listing>> GetMyListingsAsync(Guid ownerId, string? status = null, CancellationToken ct = default);
        Task<Listing?> GetUserListingAsync(Guid id, Guid ownerId, bool track = false, CancellationToken ct = default);

        Task<IReadOnlyList<Listing>> GetActiveByUserIdAsync(Guid userId, CancellationToken ct = default);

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
