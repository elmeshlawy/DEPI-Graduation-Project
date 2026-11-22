using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Listing;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IListingService
    {
        Task<Result<PagedResult<ListingCardDto>>> BrowseAsync(ListingFilterDto filter, int page = 1, CancellationToken ct = default);

        Task<Result<ListingDetailsDto>> GetDetailsAsync(Guid id, Guid? currentUserId = null, CancellationToken ct = default);

        Task<Result<IReadOnlyList<ListingCardDto>>> GetSimilarAsync(Guid listingId, CancellationToken ct = default);

        Task<Result<IReadOnlyList<ListingCardDto>>> GetLatestAsync(int count = 8, CancellationToken ct = default);

        Task<Result<Guid>> CreateAsync(Guid userId, CreateListingDto dto, CancellationToken ct = default);

        Task<Result> UpdateAsync(Guid userId, Guid id, UpdateListingDto dto, CancellationToken ct = default);

        Task<Result> DeactivateAsync(Guid userId, Guid id, CancellationToken ct = default);

        Task<Result> ReactivateAsync(Guid userId, Guid id, CancellationToken ct = default);

        Task<Result> DeleteAsync(Guid userId, Guid id, CancellationToken ct = default);

        Task<Result<MyListingsSummaryDto>> GetMyListingsAsync(Guid userId, string? statusFilter = null, CancellationToken ct = default);

        Task<Result<ListingFormOptionsDto>> GetFormOptionsAsync(CancellationToken ct = default);
    }
}
