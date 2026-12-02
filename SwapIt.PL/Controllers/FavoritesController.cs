using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    [Authorize(Roles = "User")]
    public class FavoritesController : BaseController
    {
        private readonly IFavoriteService _favoriteService;

        public FavoritesController(IFavoriteService favoriteService)
        {
            _favoriteService = favoriteService;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] int page = 1, CancellationToken ct = default)
        {
            var p = Math.Max(1, page);
            var res = await _favoriteService.GetMyFavoritesAsync(CurrentUserId, p, 12, ct);
            if (!res.IsSuccess)
            {
                return HandleFailure(res, "Index", "Home");
            }

            var listings = (res.Data?.Items ?? Array.Empty<ListingCardDto>())
                .Select(l => l.ToEntity())
                .ToList();

            var totalCount = res.Data?.TotalCount ?? 0;

            var model = new FavoritesIndexViewModel
            {
                FavoriteListings = listings,
                Pagination = new PaginationViewModel
                {
                    Page = p,
                    PageSize = 12,
                    TotalItems = totalCount
                }
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Toggle(Guid id, CancellationToken ct)
        {
            var res = await _favoriteService.ToggleAsync(CurrentUserId, id, ct);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = res.IsSuccess, isFavorited = res.IsSuccess && res.Data, message = res.IsSuccess ? null : res.Message });
            }

            if (!res.IsSuccess)
            {
                TempData["Error"] = res.Message;
            }

            // Non-JavaScript fallback: go back to the page the heart was clicked on (Referer is an absolute URL).
            var referer = Request.Headers["Referer"].ToString();
            if (Uri.TryCreate(referer, UriKind.Absolute, out var refererUri) &&
                string.Equals(refererUri.Host, Request.Host.Host, StringComparison.OrdinalIgnoreCase))
            {
                return LocalRedirect(refererUri.PathAndQuery);
            }

            return RedirectToAction("Index");
        }
    }
}
