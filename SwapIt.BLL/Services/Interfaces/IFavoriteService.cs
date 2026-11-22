using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Listing;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IFavoriteService
    {
        Task<Result<bool>> ToggleAsync(Guid userId, Guid listingId, CancellationToken ct = default);

        Task<Result<PagedResult<ListingCardDto>>> GetMyFavoritesAsync(Guid userId, int page = 1, int pageSize = 12, CancellationToken ct = default);

        Task<Result<IReadOnlyList<Guid>>> GetFavoriteIdsAsync(Guid userId, CancellationToken ct = default);
    }
}
