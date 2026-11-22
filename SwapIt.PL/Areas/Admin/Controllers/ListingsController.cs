using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.PL.Areas.Admin.Extensions;
using SwapIt.PL.ViewModels;
using SwapIt.PL.ViewModels.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Areas.Admin.Controllers
{
    public class ListingsController : AdminBaseController
    {
        private readonly IAdminListingService _adminListingService;
        private readonly ICategoryService _categoryService;
        private readonly ILogger<ListingsController> _logger;

        public ListingsController(
            IAdminListingService adminListingService,
            ICategoryService categoryService,
            ILogger<ListingsController> logger)
        {
            _adminListingService = adminListingService;
            _categoryService = categoryService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] AdminListingsFilterViewModel filter, CancellationToken ct = default)
        {
            filter ??= new AdminListingsFilterViewModel();

            var categoriesResult = await _categoryService.GetActiveCategoriesAsync(ct);
            var categories = categoriesResult.IsSuccess
                ? categoriesResult.Value.Select(c => new Category { Id = c.Id, Name = c.Name, IsActive = c.IsActive }).ToList()
                : new List<Category>();

            var filterDto = new AdminListingFilterDto
            {
                Search = filter.Search,
                Status = filter.Status,
                CategoryId = filter.CategoryId,
                ListingType = filter.ListingType,
                Governorate = filter.Governorate,
                Page = filter.Page < 1 ? 1 : filter.Page,
                PageSize = 15
            };

            var result = await _adminListingService.GetListingsAsync(CurrentUserId, filterDto, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(new AdminListingsIndexViewModel
                {
                    Filter = filter,
                    Categories = categories
                });
            }

            var paged = result.Value;
            var routeValues = new Dictionary<string, string>();
            if (!string.IsNullOrWhiteSpace(filter.Search)) routeValues["search"] = filter.Search;
            if (filter.Status.HasValue) routeValues["status"] = filter.Status.Value.ToString();
            if (filter.CategoryId.HasValue) routeValues["categoryId"] = filter.CategoryId.Value.ToString();
            if (filter.ListingType.HasValue) routeValues["listingType"] = filter.ListingType.Value.ToString();
            if (!string.IsNullOrWhiteSpace(filter.Governorate)) routeValues["governorate"] = filter.Governorate;

            var vm = new AdminListingsIndexViewModel
            {
                Filter = filter,
                Listings = paged.Items.Select(l => l.ToViewModel()).ToList(),
                Categories = categories,
                TotalListings = paged.TotalCount,
                Pagination = new PaginationViewModel
                {
                    CurrentPage = paged.Page,
                    TotalPages = paged.TotalPages,
                    TotalItems = paged.TotalCount,
                    PageSize = paged.PageSize,
                    Action = nameof(Index),
                    Controller = "Listings",
                    RouteValues = routeValues
                }
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(Guid listingId, string action, string reason, string? returnUrl, CancellationToken ct = default)
        {
            if (listingId == Guid.Empty)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
            {
                TempData["Error"] = "Action reason must be at least 5 characters.";
                return RedirectToLocalOrFallback(returnUrl, nameof(Index));
            }

            _logger.LogInformation("Admin {AdminId} performing action '{Action}' on listing {ListingId}. Reason: {Reason}",
                CurrentUserId, action, listingId, reason);

            var dto = new AdminListingActionDto
            {
                ListingId = listingId,
                Reason = reason.Trim()
            };

            Result result;
            string successMsg;

            switch (action?.ToLowerInvariant())
            {
                case "deactivate":
                    result = await _adminListingService.DeactivateListingAsync(CurrentUserId, dto, ct);
                    successMsg = "Listing has been deactivated.";
                    break;

                case "reactivate":
                    result = await _adminListingService.ReactivateListingAsync(CurrentUserId, dto, ct);
                    successMsg = "Listing has been reactivated.";
                    break;

                case "remove":
                    result = await _adminListingService.RemoveListingAsync(CurrentUserId, dto, ct);
                    successMsg = "Listing has been permanently removed.";
                    break;

                default:
                    TempData["Error"] = "Invalid moderation action.";
                    return RedirectToLocalOrFallback(returnUrl, nameof(Index));
            }

            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = successMsg;
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Deactivate(Guid id, string reason, string? returnUrl, CancellationToken ct = default)
        {
            return ChangeStatus(id, "deactivate", reason, returnUrl, ct);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Reactivate(Guid id, string reason, string? returnUrl, CancellationToken ct = default)
        {
            return ChangeStatus(id, "reactivate", reason, returnUrl, ct);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Remove(Guid id, string reason, string? returnUrl, CancellationToken ct = default)
        {
            return ChangeStatus(id, "remove", reason, returnUrl, ct);
        }
    }
}
