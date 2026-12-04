using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Category;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.Rules;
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
    public class ListingService : IListingService
    {
        private static readonly string[] AllowedSorts = { "newest", "price_asc", "price_desc" };

        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileStorageService _fileStorageService;
        private readonly INotificationService _notificationService;
        private readonly TimeProvider _timeProvider;

        public ListingService(
            IUnitOfWork unitOfWork,
            IFileStorageService fileStorageService,
            INotificationService notificationService,
            TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _fileStorageService = fileStorageService;
            _notificationService = notificationService;
            _timeProvider = timeProvider;
        }

        public async Task<Result<PagedResult<ListingCardDto>>> BrowseAsync(ListingFilterDto filter, int page = 1, CancellationToken ct = default)
        {
            if (page < 1) page = 1;
            var pageSize = filter.PageSize > 0 ? Math.Clamp(filter.PageSize, 1, 48) : 12;

            var safeQuery = filter.Query?.Trim();
            if (!string.IsNullOrWhiteSpace(safeQuery) && safeQuery.Length > 100)
            {
                safeQuery = safeQuery[..100];
            }

            var safeSort = !string.IsNullOrWhiteSpace(filter.SortBy) && AllowedSorts.Contains(filter.SortBy.ToLowerInvariant())
                ? filter.SortBy.ToLowerInvariant()
                : "newest";

            var (items, totalCount) = await _unitOfWork.Listings.SearchActivePagedAsync(
                safeQuery,
                filter.ListingType,
                filter.CategoryId,
                filter.Governorate,
                filter.Condition,
                filter.MinPrice,
                filter.MaxPrice,
                safeSort,
                page,
                pageSize,
                filter.ExcludeOwnerId,
                ct);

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
                IsFavorite = false
            }).ToList();

            var normalizedFilter = new ListingFilterDto
            {
                Query = safeQuery,
                ListingType = filter.ListingType,
                CategoryId = filter.CategoryId,
                Governorate = filter.Governorate,
                Condition = filter.Condition,
                MinPrice = filter.MinPrice,
                MaxPrice = filter.MaxPrice,
                SortBy = safeSort,
                Page = page,
                PageSize = pageSize,
                ExcludeOwnerId = filter.ExcludeOwnerId
            };

            var paged = new PagedResult<ListingCardDto>(dtos, totalCount, page, pageSize, normalizedFilter);
            return Result<PagedResult<ListingCardDto>>.Ok(paged);
        }

        public async Task<Result<ListingDetailsDto>> GetDetailsAsync(Guid id, Guid? currentUserId = null, CancellationToken ct = default)
        {
            var listing = await _unitOfWork.Listings.GetDetailsAsync(id, ct);
            if (listing == null || listing.IsDeleted)
            {
                return Result<ListingDetailsDto>.Fail(ErrorCode.NotFound, "Listing not found.");
            }

            var isOwner = currentUserId.HasValue && listing.OwnerId == currentUserId.Value;
            var isFavorited = currentUserId.HasValue && await _unitOfWork.Favorites.IsFavoriteAsync(currentUserId.Value, id, ct);

            bool isCurrentUserBlocked = false;
            if (currentUserId.HasValue)
            {
                var currentUser = await _unitOfWork.Repository<ApplicationUser>().GetByIdAsync(currentUserId.Value, ct);
                isCurrentUserBlocked = currentUser?.IsBlocked == true;
            }

            var (ownerRating, ownerReviewCount) = await _unitOfWork.Reviews.GetUserRatingStatsAsync(listing.OwnerId, ct);
            var similarEntities = await _unitOfWork.Listings.GetSimilarListingsAsync(id, listing.CategoryId, max: 4, ct);

            var similarDtos = similarEntities.Select(s => new ListingCardDto
            {
                Id = s.Id,
                Title = s.Title,
                CoverImagePath = s.ListingImages.FirstOrDefault(i => i.IsCover)?.ImagePath
                                 ?? s.ListingImages.FirstOrDefault()?.ImagePath
                                 ?? "/images/placeholder.svg",
                ListingType = s.ListingType,
                Condition = s.Condition,
                Status = s.Status,
                Price = s.Price,
                WantedDescription = s.WantedDescription,
                Governorate = s.Governorate,
                CreatedAt = s.CreatedAt
            }).ToList();

            var isAvailable = listing.Status == ListingStatus.Active;
            var canBuy = isAvailable &&
                         (listing.ListingType == ListingType.Sale || listing.ListingType == ListingType.Both) &&
                         !isOwner &&
                         !isCurrentUserBlocked;

            var canProposeSwap = isAvailable &&
                                 (listing.ListingType == ListingType.Swap || listing.ListingType == ListingType.Both) &&
                                 !isOwner &&
                                 !isCurrentUserBlocked;

            var missingCategoryIds = listing.ListingAcceptedCategories
                .Where(lac => lac.Category == null || string.IsNullOrWhiteSpace(lac.Category.Name))
                .Select(lac => lac.CategoryId)
                .Distinct()
                .ToList();

            Dictionary<Guid, string>? categoryMap = null;
            if (missingCategoryIds.Count > 0)
            {
                var loadedCategories = await _unitOfWork.Categories.Query()
                    .Where(c => missingCategoryIds.Contains(c.Id))
                    .Select(c => new { c.Id, c.Name })
                    .ToListAsync(ct);
                categoryMap = loadedCategories.ToDictionary(c => c.Id, c => c.Name);
            }

            var (resolvedDirection, resolvedCashTopUp) = PriceDifferenceRules.Resolve(listing);

            var dto = new ListingDetailsDto
            {
                Id = listing.Id,
                Title = listing.Title,
                Description = listing.Description,
                CategoryId = listing.CategoryId,
                CategoryName = listing.Category?.Name ?? string.Empty,
                Condition = listing.Condition,
                Governorate = listing.Governorate,
                ListingType = listing.ListingType,
                Price = listing.Price,
                AcceptAnyCategory = listing.AcceptAnyCategory,
                WantedDescription = listing.WantedDescription,
                PriceDifferenceDirection = resolvedDirection,
                CashTopUp = resolvedCashTopUp,
                Status = listing.Status,
                CreatedAt = listing.CreatedAt,
                Images = listing.ListingImages.OrderBy(i => i.SortOrder).Select(i => new ListingImageDto
                {
                    Id = i.Id,
                    ImagePath = i.ImagePath,
                    IsCover = i.IsCover,
                    SortOrder = i.SortOrder
                }).ToList(),
                AcceptedCategories = listing.ListingAcceptedCategories.Select(lac => new ListingAcceptedCategoryDto
                {
                    CategoryId = lac.CategoryId,
                    CategoryName = !string.IsNullOrWhiteSpace(lac.Category?.Name)
                        ? lac.Category.Name
                        : (categoryMap != null && categoryMap.TryGetValue(lac.CategoryId, out var catName) ? catName : string.Empty)
                }).ToList(),
                OwnerId = listing.OwnerId,
                OwnerFullName = listing.Owner?.FullName ?? "SwapIt Member",
                OwnerAvatarPath = listing.Owner?.AvatarPath,
                OwnerGovernorate = listing.Governorate,
                OwnerRating = ownerRating,
                OwnerReviewCount = ownerReviewCount,
                SimilarListings = similarDtos,
                CanBuy = canBuy,
                CanProposeSwap = canProposeSwap,
                IsOwner = isOwner,
                IsAvailable = isAvailable,
                IsFavorite = isFavorited
            };

            return Result<ListingDetailsDto>.Ok(dto);
        }

        public async Task<Result<IReadOnlyList<ListingCardDto>>> GetSimilarAsync(Guid listingId, CancellationToken ct = default)
        {
            var listing = await _unitOfWork.Listings.GetByIdAsync(listingId, ct);
            if (listing == null)
                return Result<IReadOnlyList<ListingCardDto>>.Ok(Array.Empty<ListingCardDto>());

            var similar = await _unitOfWork.Listings.GetSimilarListingsAsync(listingId, listing.CategoryId, max: 4, ct);
            var dtos = similar.Select(s => new ListingCardDto
            {
                Id = s.Id,
                Title = s.Title,
                CoverImagePath = s.ListingImages.FirstOrDefault(i => i.IsCover)?.ImagePath
                                 ?? s.ListingImages.FirstOrDefault()?.ImagePath
                                 ?? "/images/placeholder.svg",
                ListingType = s.ListingType,
                Condition = s.Condition,
                Status = s.Status,
                Price = s.Price,
                WantedDescription = s.WantedDescription,
                Governorate = s.Governorate,
                CreatedAt = s.CreatedAt
            }).ToList();

            return Result<IReadOnlyList<ListingCardDto>>.Ok(dtos);
        }

        public async Task<Result<IReadOnlyList<ListingCardDto>>> GetLatestAsync(int count = 8, CancellationToken ct = default)
        {
            var (items, _) = await _unitOfWork.Listings.SearchActivePagedAsync(
                null, null, null, null, null, null, null, "newest", 1, count, excludeOwnerId: null, ct: ct);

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
                CreatedAt = l.CreatedAt
            }).ToList();

            return Result<IReadOnlyList<ListingCardDto>>.Ok(dtos);
        }

        public async Task<Result<Guid>> CreateAsync(Guid userId, CreateListingDto dto, CancellationToken ct = default)
        {
            // BR-16: Blocked users cannot create listings
            var user = await _unitOfWork.Repository<ApplicationUser>().GetByIdAsync(userId, ct);
            if (user == null || user.IsBlocked)
            {
                return Result<Guid>.Fail(ErrorCode.Forbidden, "Your account is not permitted to create listings.");
            }

            // BR-01: Validation
            var validation = await ValidateListingFieldsAsync(dto.Title, dto.Description, dto.CategoryId, dto.Condition, dto.Governorate, dto.ListingType, dto.Price, dto.AcceptAnyCategory, dto.AcceptedCategoryIds, dto.PriceDifferenceDirection, dto.CashTopUp, ct);
            if (!validation.IsSuccess)
                return Result<Guid>.Fail(validation.ErrorCode, validation.Message, validation.Errors);

            // BR-15: 1 to 6 images required
            if (dto.Images == null || dto.Images.Count < 1 || dto.Images.Count > 6)
            {
                return Result<Guid>.Fail(ErrorCode.ValidationError, "Please upload between 1 and 6 photos for your listing.");
            }

            // Save uploaded images safely; clean up written files if any step fails
            var savedFileUrls = new List<string>();
            try
            {
                foreach (var file in dto.Images)
                {
                    var saveResult = await _fileStorageService.SaveAsync(file, "listings", ct);
                    if (!saveResult.IsSuccess)
                        throw new InvalidOperationException(saveResult.Message);

                    savedFileUrls.Add(saveResult.Data!);
                }
            }
            catch (Exception ex)
            {
                foreach (var fileUrl in savedFileUrls)
                {
                    _fileStorageService.Delete(fileUrl);
                }
                return Result<Guid>.Fail(ErrorCode.StorageError, $"Photo upload failed: {ex.Message}");
            }

            // Price rule: Swap forces price to null
            decimal? finalPrice = dto.ListingType == ListingType.Swap ? null : dto.Price;
            var (resolvedDirection, resolvedAmount) = dto.ListingType != ListingType.Sale
                ? PriceDifferenceRules.Resolve(dto.PriceDifferenceDirection, dto.CashTopUp)
                : (PriceDifferenceDirection.None, 0m);

            var listing = new Listing
            {
                OwnerId = userId,
                CategoryId = dto.CategoryId,
                Title = dto.Title.Trim(),
                Description = dto.Description.Trim(),
                Condition = dto.Condition,
                Governorate = dto.Governorate.Trim(),
                ListingType = dto.ListingType,
                Price = finalPrice,
                AcceptAnyCategory = dto.AcceptAnyCategory,
                WantedDescription = dto.ListingType != ListingType.Sale ? dto.WantedDescription?.Trim() : null,
                PriceDifferenceDirection = resolvedDirection,
                CashTopUp = resolvedAmount,
                Status = ListingStatus.Active, // New listings are Active immediately
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };

            for (int i = 0; i < savedFileUrls.Count; i++)
            {
                listing.ListingImages.Add(new ListingImage
                {
                    ImagePath = savedFileUrls[i],
                    IsCover = (i == 0),
                    SortOrder = i + 1
                });
            }

            if (dto.ListingType != ListingType.Sale && !dto.AcceptAnyCategory && dto.AcceptedCategoryIds != null)
            {
                foreach (var catId in dto.AcceptedCategoryIds.Distinct())
                {
                    listing.ListingAcceptedCategories.Add(new ListingAcceptedCategory
                    {
                        CategoryId = catId
                    });
                }
            }

            await _unitOfWork.Listings.AddAsync(listing, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            return Result<Guid>.Ok(listing.Id);
        }

        public async Task<Result> UpdateAsync(Guid userId, Guid id, UpdateListingDto dto, CancellationToken ct = default)
        {
            // IDOR Protection: must belong to current user
            var listing = await _unitOfWork.Listings.GetUserListingAsync(id, userId, track: true, ct);
            if (listing == null || listing.IsDeleted)
                return Result.Fail(ErrorCode.NotFound, "Listing not found.");

            // BR-14: Only Active listings can be edited, and only when HasActiveOrderForListingAsync is false
            if (listing.Status != ListingStatus.Active)
                return Result.Fail(ErrorCode.InvalidOperation, "Only active listings can be edited.");

            if (await _unitOfWork.Orders.HasActiveOrderForListingAsync(id, ct))
                return Result.Fail(ErrorCode.InvalidOperation, "Cannot edit a listing that has an open order.");

            var validation = await ValidateListingFieldsAsync(dto.Title, dto.Description, dto.CategoryId, dto.Condition, dto.Governorate, dto.ListingType, dto.Price, dto.AcceptAnyCategory, dto.AcceptedCategoryIds, dto.PriceDifferenceDirection, dto.CashTopUp, ct);
            if (!validation.IsSuccess)
                return Result.Fail(validation.ErrorCode, validation.Message, validation.Errors);

            // Validate total photo count between 1 and 6
            var keepingImages = listing.ListingImages.Where(img => dto.KeepImageIds.Contains(img.Id)).OrderBy(img => img.SortOrder).ToList();
            var newImagesCount = dto.NewImages?.Count ?? 0;
            var totalPhotos = keepingImages.Count + newImagesCount;

            if (totalPhotos < 1 || totalPhotos > 6)
                return Result.Fail(ErrorCode.ValidationError, "Listings must have between 1 and 6 photos.");

            var newlySavedFileUrls = new List<string>();
            if (dto.NewImages != null && dto.NewImages.Any())
            {
                try
                {
                    foreach (var file in dto.NewImages)
                    {
                        var saveRes = await _fileStorageService.SaveAsync(file, "listings", ct);
                        if (!saveRes.IsSuccess)
                            throw new InvalidOperationException(saveRes.Message);

                        newlySavedFileUrls.Add(saveRes.Data!);
                    }
                }
                catch (Exception ex)
                {
                    foreach (var fileUrl in newlySavedFileUrls)
                    {
                        _fileStorageService.Delete(fileUrl);
                    }
                    return Result.Fail(ErrorCode.StorageError, $"Photo upload failed: {ex.Message}");
                }
            }

            var removedImages = listing.ListingImages.Except(keepingImages).ToList();
            foreach (var image in removedImages)
                listing.ListingImages.Remove(image);

            listing.Title = dto.Title.Trim();
            listing.Description = dto.Description.Trim();
            listing.CategoryId = dto.CategoryId;
            listing.Condition = dto.Condition;
            listing.Governorate = dto.Governorate.Trim();
            listing.ListingType = dto.ListingType;
            listing.Price = dto.ListingType == ListingType.Swap ? null : dto.Price;
            listing.AcceptAnyCategory = dto.AcceptAnyCategory;
            listing.WantedDescription = dto.ListingType != ListingType.Sale ? dto.WantedDescription?.Trim() : null;
            var (resolvedDirection, resolvedAmount) = dto.ListingType != ListingType.Sale
                ? PriceDifferenceRules.Resolve(dto.PriceDifferenceDirection, dto.CashTopUp)
                : (PriceDifferenceDirection.None, 0m);
            listing.PriceDifferenceDirection = resolvedDirection;
            listing.CashTopUp = resolvedAmount;

            int sortOrder = 1;
            foreach (var image in keepingImages)
            {
                image.IsCover = sortOrder == 1;
                image.SortOrder = sortOrder++;
            }

            foreach (var url in newlySavedFileUrls)
            {
                listing.ListingImages.Add(new ListingImage
                {
                    ImagePath = url,
                    IsCover = (sortOrder == 1),
                    SortOrder = sortOrder++
                });
            }

            var wantedCategories = (dto.AcceptedCategoryIds ?? new List<Guid>()).ToHashSet();
            if (dto.ListingType == ListingType.Sale || dto.AcceptAnyCategory)
                wantedCategories.Clear();

            foreach (var link in listing.ListingAcceptedCategories.ToList())
            {
                if (!wantedCategories.Remove(link.CategoryId))
                    listing.ListingAcceptedCategories.Remove(link);
            }
            foreach (var categoryId in wantedCategories)
                listing.ListingAcceptedCategories.Add(new ListingAcceptedCategory { CategoryId = categoryId });

            try
            {
                await _unitOfWork.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                foreach (var url in newlySavedFileUrls)
                    _fileStorageService.Delete(url);
                return Result.Fail(ErrorCode.Conflict, "This listing was modified by another operation. Please refresh and try again.");
            }
            foreach (var image in removedImages)
                _fileStorageService.Delete(image.ImagePath);

            return Result.Ok();
        }

        public async Task<Result> DeactivateAsync(Guid userId, Guid id, CancellationToken ct = default)
        {
            var listing = await _unitOfWork.Listings.GetUserListingAsync(id, userId, track: true, ct);
            if (listing == null || listing.IsDeleted)
                return Result.Fail(ErrorCode.NotFound, "Listing not found.");

            if (await _unitOfWork.Orders.HasActiveOrderForListingAsync(id, ct))
                return Result.Fail(ErrorCode.InvalidOperation, "Cannot deactivate a listing that has an open order.");

            if (listing.Status != ListingStatus.Active)
                return Result.Fail(ErrorCode.InvalidOperation, "Only active listings can be deactivated.");

            listing.Status = ListingStatus.Inactive;
            await _unitOfWork.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result> ReactivateAsync(Guid userId, Guid id, CancellationToken ct = default)
        {
            var listing = await _unitOfWork.Listings.GetUserListingAsync(id, userId, track: true, ct);
            if (listing == null || listing.IsDeleted)
                return Result.Fail(ErrorCode.NotFound, "Listing not found.");

            if (listing.Status != ListingStatus.Inactive)
                return Result.Fail(ErrorCode.InvalidOperation, "Only inactive listings can be reactivated.");

            listing.Status = ListingStatus.Active;
            await _unitOfWork.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result> DeleteAsync(Guid userId, Guid id, CancellationToken ct = default)
        {
            var listing = await _unitOfWork.Listings.GetUserListingAsync(id, userId, track: true, ct);
            if (listing == null || listing.IsDeleted)
                return Result.Fail(ErrorCode.NotFound, "Listing not found.");

            if (listing.Status != ListingStatus.Active && listing.Status != ListingStatus.Inactive)
                return Result.Fail(ErrorCode.InvalidOperation, "This listing cannot be deleted in its current state.");

            if (await _unitOfWork.Orders.HasActiveOrderForListingAsync(id, ct))
                return Result.Fail(ErrorCode.InvalidOperation, "Cannot delete a listing that has an open order.");

            await _unitOfWork.BeginTransactionAsync(ct);
            try
            {
                listing.IsDeleted = true;

                // Close all pending proposals where this listing is target or offered
                var pendingProposals = await _unitOfWork.SwapProposals
                    .Query(track: true)
                    .Include(p => p.TargetListing)
                    .Include(p => p.OfferedListing)
                    .Where(p => (p.TargetListingId == id || p.OfferedListingId == id) && p.Status == ProposalStatus.Pending)
                    .ToListAsync(ct);

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                foreach (var proposal in pendingProposals)
                {
                    proposal.Status = ProposalStatus.Closed;
                    proposal.RespondedAt = now;
                    proposal.ResponseReason = "Listing was removed by owner.";

                    var notifiedUserId = proposal.TargetListingId == id
                        ? proposal.ProposerId
                        : (proposal.TargetListing?.OwnerId ?? proposal.ProposerId);

                    _notificationService.Create(
                        notifiedUserId,
                        NotificationType.ProposalClosed,
                        "Swap Proposal Closed",
                        $"A swap proposal involving '{listing.Title}' has been closed because the listing was deleted.",
                        relatedEntityId: proposal.Id,
                        relatedEntityType: "SwapProposal");
                }

                await _unitOfWork.SaveChangesAsync(ct);
                await _unitOfWork.CommitAsync(ct);
                return Result.Ok();
            }
            catch
            {
                await _unitOfWork.RollbackAsync(ct);
                throw;
            }
        }

        public async Task<Result<MyListingsSummaryDto>> GetMyListingsAsync(Guid userId, string? statusFilter = null, CancellationToken ct = default)
        {
            var allListings = await _unitOfWork.Listings.GetMyListingsAsync(userId, null, ct);

            var allCount = allListings.Count;
            var activeCount = allListings.Count(l => l.Status == ListingStatus.Active);
            var reservedCount = allListings.Count(l => l.Status == ListingStatus.Reserved);
            var soldCount = allListings.Count(l => l.Status == ListingStatus.Sold);
            var swappedCount = allListings.Count(l => l.Status == ListingStatus.Swapped);
            var inactiveCount = allListings.Count(l => l.Status == ListingStatus.Inactive);

            var filtered = (statusFilter?.Trim().ToLowerInvariant()) switch
            {
                "active" => allListings.Where(l => l.Status == ListingStatus.Active),
                "reserved" => allListings.Where(l => l.Status == ListingStatus.Reserved),
                "sold" => allListings.Where(l => l.Status == ListingStatus.Sold),
                "swapped" => allListings.Where(l => l.Status == ListingStatus.Swapped),
                "inactive" => allListings.Where(l => l.Status == ListingStatus.Inactive),
                _ => allListings
            };

            var items = new List<MyListingItemDto>();
            foreach (var l in filtered)
            {
                var hasOpenOrder = await _unitOfWork.Orders.HasActiveOrderForListingAsync(l.Id, ct);
                var openProposalsCount = await _unitOfWork.SwapProposals
                    .Query()
                    .CountAsync(p => (p.TargetListingId == l.Id || p.OfferedListingId == l.Id) && p.Status == ProposalStatus.Pending, ct);

                items.Add(new MyListingItemDto
                {
                    Id = l.Id,
                    Title = l.Title,
                    CoverImagePath = l.ListingImages.FirstOrDefault(i => i.IsCover)?.ImagePath
                                     ?? l.ListingImages.FirstOrDefault()?.ImagePath
                                     ?? "/images/placeholder.svg",
                    ListingType = l.ListingType,
                    Price = l.Price,
                    Status = l.Status,
                    Condition = l.Condition,
                    Governorate = l.Governorate,
                    CreatedAt = l.CreatedAt,
                    HasOpenOrder = hasOpenOrder,
                    OpenProposalsCount = openProposalsCount
                });
            }

            var summary = new MyListingsSummaryDto
            {
                Listings = items,
                AllCount = allCount,
                ActiveCount = activeCount,
                ReservedCount = reservedCount,
                SoldCount = soldCount,
                SwappedCount = swappedCount,
                InactiveCount = inactiveCount
            };

            return Result<MyListingsSummaryDto>.Ok(summary);
        }

        public async Task<Result<ListingFormOptionsDto>> GetFormOptionsAsync(CancellationToken ct = default)
        {
            var categories = await _unitOfWork.Categories.GetActiveCategoriesAsync(ct);
            var categoryOptions = categories
                .OrderBy(c => c.Name)
                .Select(c => new CategoryOptionDto { Id = c.Id, Name = c.Name })
                .ToList();

            var conditions = Enum.GetValues<ItemCondition>().ToList();
            var governorates = EgyptGovernorates.All.ToList();
            var listingTypes = Enum.GetValues<ListingType>().ToList();

            var options = new ListingFormOptionsDto
            {
                Categories = categoryOptions,
                Conditions = conditions,
                Governorates = governorates,
                ListingTypes = listingTypes
            };

            return Result<ListingFormOptionsDto>.Ok(options);
        }

        private async Task<Result> ValidateListingFieldsAsync(
            string title,
            string description,
            Guid categoryId,
            ItemCondition condition,
            string governorate,
            ListingType listingType,
            decimal? price,
            bool acceptAnyCategory,
            List<Guid>? acceptedCategoryIds,
            PriceDifferenceDirection? priceDifferenceDirection,
            decimal cashTopUp,
            CancellationToken ct)
        {
            var errors = new Dictionary<string, string[]>();

            if (string.IsNullOrWhiteSpace(title) || title.Trim().Length < 5 || title.Trim().Length > 100)
                errors["Title"] = new[] { "Title must be between 5 and 100 characters." };

            if (string.IsNullOrWhiteSpace(description) || description.Trim().Length < 20 || description.Trim().Length > 2000)
                errors["Description"] = new[] { "Description must be between 20 and 2000 characters." };

            var category = await _unitOfWork.Categories.GetByIdAsync(categoryId, ct);
            if (category == null || !category.IsActive)
                errors["CategoryId"] = new[] { "Selected category does not exist or is inactive." };

            if (!Enum.IsDefined(typeof(ItemCondition), condition))
                errors["Condition"] = new[] { "Please select a valid item condition." };

            if (string.IsNullOrWhiteSpace(governorate) || !EgyptGovernorates.IsValid(governorate))
                errors["Governorate"] = new[] { "Please select a valid Egyptian governorate." };

            if (!Enum.IsDefined(typeof(ListingType), listingType))
                errors["ListingType"] = new[] { "Please select a valid listing type (Sale, Swap, or Both)." };

            if (listingType is ListingType.Sale or ListingType.Both)
            {
                if (!price.HasValue || price.Value <= 0)
                    errors["Price"] = new[] { "Sale price is required and must be greater than zero." };
            }

            if (cashTopUp < 0)
                errors["CashTopUp"] = new[] { "Price difference cannot be negative." };

            if (listingType is ListingType.Swap or ListingType.Both)
            {
                if (priceDifferenceDirection.HasValue && !Enum.IsDefined(typeof(PriceDifferenceDirection), priceDifferenceDirection.Value))
                {
                    errors["PriceDifferenceDirection"] = new[] { "Please select a valid swap price difference option." };
                }
                else if (priceDifferenceDirection is PriceDifferenceDirection.OwnerPays or PriceDifferenceDirection.OwnerReceives && cashTopUp <= 0)
                {
                    errors["CashTopUp"] = new[] { "Please enter a positive price difference amount greater than EGP 0." };
                }
            }

            if (listingType is ListingType.Swap or ListingType.Both)
            {
                if (!acceptAnyCategory)
                {
                    if (acceptedCategoryIds == null || !acceptedCategoryIds.Any())
                    {
                        errors["AcceptedCategoryIds"] = new[] { "Please select at least one accepted category or choose 'Any Category'." };
                    }
                    else
                    {
                        foreach (var catId in acceptedCategoryIds)
                        {
                            var cat = await _unitOfWork.Categories.GetByIdAsync(catId, ct);
                            if (cat == null || !cat.IsActive)
                            {
                                errors["AcceptedCategoryIds"] = new[] { "One or more selected swap categories are invalid or inactive." };
                                break;
                            }
                        }
                    }
                }
            }

            if (errors.Any())
                return Result.Fail(ErrorCode.ValidationError, "Listing validation failed.", errors);

            return Result.Ok();
        }
    }
}
