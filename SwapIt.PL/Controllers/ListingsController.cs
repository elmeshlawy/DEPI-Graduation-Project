using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    public class ListingsController : BaseController
    {
        private readonly IListingService _listingService;
        private readonly ICategoryService _categoryService;

        // Official list of all 27 governorates (same list the BLL validates against).
        private static readonly List<string> EgyptianGovernorates = SwapIt.DAL.Models.EgyptGovernorates.All.ToList();

        public ListingsController(IListingService listingService, ICategoryService categoryService)
        {
            _listingService = listingService;
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] ListingsFilterViewModel filter, CancellationToken ct)
        {
            var categoriesRes = await _categoryService.GetActiveCategoriesAsync(ct);
            var categories = (categoriesRes.Data ?? Array.Empty<BLL.DTOs.Category.CategoryDto>())
                .Select(c => c.ToEntity())
                .ToList();

            var filterDto = new ListingFilterDto
            {
                Query = filter.Query,
                ListingType = filter.ListingType,
                CategoryId = filter.CategoryId,
                Governorate = filter.Governorate,
                Condition = filter.Condition,
                MinPrice = filter.MinPrice,
                MaxPrice = filter.MaxPrice,
                SortBy = filter.SortBy ?? "newest",
                Page = Math.Max(1, filter.Page),
                PageSize = filter.PageSize <= 0 ? 12 : filter.PageSize
            };

            var browseRes = await _listingService.BrowseAsync(filterDto, filterDto.Page, ct);

            var listings = (browseRes.Data?.Items ?? Array.Empty<ListingCardDto>())
                .Select(l => l.ToEntity())
                .ToList();

            var totalItems = browseRes.Data?.TotalCount ?? 0;

            var model = new ListingsIndexViewModel
            {
                Filter = filter,
                Listings = listings,
                TotalCount = totalItems,
                Categories = categories,
                Governorates = EgyptianGovernorates,
                Pagination = new PaginationViewModel
                {
                    Page = filterDto.Page,
                    PageSize = filterDto.PageSize,
                    TotalItems = totalItems
                }
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id, CancellationToken ct)
        {
            var res = await _listingService.GetDetailsAsync(id, CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return NotFound();
            }

            var listing = res.Data.ToEntity();
            var similar = (res.Data.SimilarListings ?? Array.Empty<ListingCardDto>())
                .Select(l => l.ToEntity())
                .ToList();

            var model = new ListingDetailsViewModel
            {
                Listing = listing,
                SimilarListings = similar,
                IsFavorited = res.Data.IsFavorite,
                IsOwner = res.Data.IsOwner,
                OwnerRating = res.Data.OwnerRating,
                OwnerReviewCount = res.Data.OwnerReviewCount
            };

            return View(model);
        }

        [Authorize(Roles = "User")]
        [HttpGet]
        public async Task<IActionResult> Create(CancellationToken ct)
        {
            var categoriesRes = await _categoryService.GetActiveCategoriesAsync(ct);
            var categories = (categoriesRes.Data ?? Array.Empty<BLL.DTOs.Category.CategoryDto>())
                .Select(c => c.ToEntity())
                .ToList();

            var model = new ListingFormViewModel
            {
                AvailableCategories = categories,
                AvailableGovernorates = EgyptianGovernorates
            };

            return View(model);
        }

        [Authorize(Roles = "User")]
        [HttpPost]
        [RequestSizeLimit(35 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 35 * 1024 * 1024)]
        public async Task<IActionResult> Create(ListingFormViewModel model, CancellationToken ct)
        {
            if (model.NewImages == null || model.NewImages.Count == 0)
            {
                ModelState.AddModelError(nameof(model.NewImages), "Please add at least one photo of your item before publishing.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateFormOptionsAsync(model, ct);
                return View(model);
            }

            var fileDtos = model.NewImages.ToDtoList();

            var createDto = new CreateListingDto
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                CategoryId = model.CategoryId,
                Condition = model.Condition,
                Governorate = model.Governorate.Trim(),
                ListingType = model.ListingType,
                Price = model.ListingType == ListingType.Swap ? null : model.Price,
                AcceptAnyCategory = model.AcceptAnyCategory,
                AcceptedCategoryIds = model.AcceptAnyCategory ? new List<Guid>() : (model.AcceptedCategoryIds ?? new List<Guid>()),
                WantedDescription = model.ListingType == ListingType.Sale ? null : model.WantedDescription?.Trim(),
                CashTopUp = model.ListingType == ListingType.Sale ? 0m : model.CashTopUp,
                Images = fileDtos
            };

            var res = await _listingService.CreateAsync(CurrentUserId, createDto, ct);
            if (!res.IsSuccess)
            {
                AddErrors(res);
                await PopulateFormOptionsAsync(model, ct);
                return View(model);
            }

            TempData["Success"] = "Your listing has been published successfully!";
            return RedirectToAction("Details", new { id = res.Data });
        }

        [Authorize(Roles = "User")]
        [HttpGet]
        public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
        {
            var res = await _listingService.GetDetailsAsync(id, CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return NotFound();
            }

            if (!res.Data.IsOwner)
            {
                return NotFound();
            }

            if (res.Data.Status == ListingStatus.Reserved || res.Data.Status == ListingStatus.Sold || res.Data.Status == ListingStatus.Swapped)
            {
                TempData["Error"] = "This listing cannot be edited in its current state.";
                return RedirectToAction("MyListings");
            }

            var categoriesRes = await _categoryService.GetActiveCategoriesAsync(ct);
            var categories = (categoriesRes.Data ?? Array.Empty<BLL.DTOs.Category.CategoryDto>())
                .Select(c => c.ToEntity())
                .ToList();

            var model = new ListingFormViewModel
            {
                Id = res.Data.Id,
                Title = res.Data.Title,
                Description = res.Data.Description,
                CategoryId = res.Data.CategoryId,
                Condition = res.Data.Condition,
                Governorate = res.Data.Governorate,
                ListingType = res.Data.ListingType,
                Price = res.Data.Price,
                AcceptAnyCategory = res.Data.AcceptAnyCategory,
                AcceptedCategoryIds = res.Data.AcceptedCategories.Select(c => c.CategoryId).ToList(),
                WantedDescription = res.Data.WantedDescription,
                CashTopUp = res.Data.CashTopUp,
                ExistingImages = res.Data.Images.Select(img => new ListingImageItemViewModel
                {
                    Id = img.Id,
                    ImagePath = img.ImagePath,
                    IsCover = img.IsCover,
                    SortOrder = img.SortOrder
                }).ToList(),
                AvailableCategories = categories,
                AvailableGovernorates = EgyptianGovernorates
            };

            return View(model);
        }

        [Authorize(Roles = "User")]
        [HttpPost]
        [RequestSizeLimit(35 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 35 * 1024 * 1024)]
        public async Task<IActionResult> Edit(Guid id, ListingFormViewModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return await RedisplayEditAsync(id, model, ct);
            }

            var fileDtos = model.NewImages.ToDtoList();

            var updateDto = new UpdateListingDto
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                CategoryId = model.CategoryId,
                Condition = model.Condition,
                Governorate = model.Governorate.Trim(),
                ListingType = model.ListingType,
                Price = model.ListingType == ListingType.Swap ? null : model.Price,
                AcceptAnyCategory = model.AcceptAnyCategory,
                AcceptedCategoryIds = model.AcceptAnyCategory ? new List<Guid>() : (model.AcceptedCategoryIds ?? new List<Guid>()),
                WantedDescription = model.ListingType == ListingType.Sale ? null : model.WantedDescription?.Trim(),
                CashTopUp = model.ListingType == ListingType.Sale ? 0m : model.CashTopUp,
                KeepImageIds = model.ExistingImageIds,
                NewImages = fileDtos
            };

            var res = await _listingService.UpdateAsync(CurrentUserId, id, updateDto, ct);
            if (!res.IsSuccess)
            {
                AddErrors(res);
                return await RedisplayEditAsync(id, model, ct);
            }

            TempData["Success"] = "Listing updated successfully.";
            return RedirectToAction("Details", new { id });
        }

        private async Task<IActionResult> RedisplayEditAsync(Guid id, ListingFormViewModel model, CancellationToken ct)
        {
            var res = await _listingService.GetDetailsAsync(id, CurrentUserId, ct);
            if (res.Data == null || !res.Data.IsOwner)
                return NotFound();

            model.Id = id;
            model.ExistingImages = res.Data.Images.Where(img => model.ExistingImageIds.Contains(img.Id)).Select(img => new ListingImageItemViewModel
                {
                    Id = img.Id,
                    ImagePath = img.ImagePath,
                    IsCover = img.IsCover,
                    SortOrder = img.SortOrder
                }).ToList();
            await PopulateFormOptionsAsync(model, ct);
            return View("Edit", model);
        }

        [Authorize(Roles = "User")]
        [HttpGet]
        public async Task<IActionResult> MyListings([FromQuery] string? status = null, CancellationToken ct = default)
        {
            var res = await _listingService.GetMyListingsAsync(CurrentUserId, status, ct);
            if (!res.IsSuccess)
            {
                return HandleFailure(res, "Index", "Home");
            }

            var summary = res.Data;
            var listings = (summary?.Listings ?? Array.Empty<MyListingItemDto>())
                .Select(l => l.ToViewModel())
                .ToList();

            var model = new MyListingsViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(status) ? "all" : status.Trim().ToLowerInvariant(),
                Listings = listings,
                AllCount = summary?.AllCount ?? 0,
                ActiveCount = summary?.ActiveCount ?? 0,
                ReservedCount = summary?.ReservedCount ?? 0,
                SoldCount = summary?.SoldCount ?? 0,
                SwappedCount = summary?.SwappedCount ?? 0,
                InactiveCount = summary?.InactiveCount ?? 0
            };

            return View(model);
        }

        [Authorize(Roles = "User")]
        [HttpPost]
        public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
        {
            var res = await _listingService.DeactivateAsync(CurrentUserId, id, ct);
            return HandleResult(res, "Listing deactivated.", "MyListings");
        }

        [Authorize(Roles = "User")]
        [HttpPost]
        public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
        {
            var res = await _listingService.ReactivateAsync(CurrentUserId, id, ct);
            return HandleResult(res, "Listing reactivated.", "MyListings");
        }

        [Authorize(Roles = "User")]
        [HttpPost]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var res = await _listingService.DeleteAsync(CurrentUserId, id, ct);
            return HandleResult(res, "Listing deleted successfully.", "MyListings");
        }

        private async Task PopulateFormOptionsAsync(ListingFormViewModel model, CancellationToken ct)
        {
            var categoriesRes = await _categoryService.GetActiveCategoriesAsync(ct);
            model.AvailableCategories = (categoriesRes.Data ?? Array.Empty<BLL.DTOs.Category.CategoryDto>())
                .Select(c => c.ToEntity())
                .ToList();
            model.AvailableGovernorates = EgyptianGovernorates;
        }
    }
}
