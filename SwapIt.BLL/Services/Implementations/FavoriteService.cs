using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class FavoriteService : IFavoriteService
    {
        private readonly IUnitOfWork _unitOfWork;

        public FavoriteService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<bool>> ToggleAsync(Guid userId, Guid listingId, CancellationToken ct = default)
        {
            // Only Active listings can be favorited
            var listing = await _unitOfWork.Listings.GetByIdAsync(listingId, ct);
            if (listing == null || listing.Status != ListingStatus.Active || listing.IsDeleted)
            {
                return Result<bool>.Fail(ErrorCode.NotFound, "Listing not found or is no longer active.");
            }

            var isFavorited = await _unitOfWork.Favorites.ToggleFavoriteAsync(userId, listingId, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            return Result<bool>.Ok(isFavorited);
        }

        public async Task<Result<PagedResult<ListingCardDto>>> GetMyFavoritesAsync(Guid userId, int page = 1, int pageSize = 12, CancellationToken ct = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 12;

            var (items, totalCount) = await _unitOfWork.Favorites.GetUserFavoritesPagedAsync(userId, page, pageSize, ct);

            var dtos = items.Select(l => new ListingCardDto
            {
                Id = l.Id,
                Title = l.Title,
                CoverImagePath = l.ListingImages.FirstOrDefault(i => i.IsCover)?.ImagePath
                                 ?? l.ListingImages.FirstOrDefault()?.ImagePath
                                 ?? "/images/placeholder.svg",
                ListingType = l.ListingType,
                Condition = l.Condition,
                Status = l.Status,
                Price = l.Price,
                WantedDescription = l.WantedDescription,
                Governorate = l.Governorate,
                CreatedAt = l.CreatedAt,
                IsFavorite = true
            }).ToList();

            var paged = new PagedResult<ListingCardDto>(dtos, totalCount, page, pageSize);
            return Result<PagedResult<ListingCardDto>>.Ok(paged);
        }

        public async Task<Result<IReadOnlyList<Guid>>> GetFavoriteIdsAsync(Guid userId, CancellationToken ct = default)
        {
            var ids = await _unitOfWork.Favorites.GetUserFavoriteListingIdsAsync(userId, ct);
            return Result<IReadOnlyList<Guid>>.Ok(ids);
        }
    }
}
