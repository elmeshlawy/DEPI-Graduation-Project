using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.PL.Extensions;
using SwapIt.PL.Models;
using SwapIt.PL.ViewModels;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ICategoryService _categoryService;
        private readonly IListingService _listingService;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(
            ICategoryService categoryService,
            IListingService listingService,
            UserManager<ApplicationUser> userManager)
        {
            _categoryService = categoryService;
            _listingService = listingService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var categoriesResult = await _categoryService.GetActiveCategoriesAsync(ct);
            var categories = (categoriesResult.Data ?? System.Array.Empty<BLL.DTOs.Category.CategoryDto>())
                .Select(c => c.ToEntity())
                .ToList();

            var latestResult = await _listingService.GetLatestAsync(8, ct);
            var latestListings = (latestResult.Data ?? System.Array.Empty<ListingCardDto>())
                .Select(l => l.ToEntity())
                .ToList();

            var swapsFilter = new ListingFilterDto
            {
                ListingType = ListingType.Swap,
                Page = 1,
                PageSize = 4,
                SortBy = "newest"
            };
            var swapsResult = await _listingService.BrowseAsync(swapsFilter, 1, ct);
            var featuredSwaps = (swapsResult.Data?.Items ?? System.Array.Empty<ListingCardDto>())
                .Select(l => l.ToEntity())
                .ToList();

            var allActiveFilter = new ListingFilterDto
            {
                Page = 1,
                PageSize = 1
            };
            var allActiveResult = await _listingService.BrowseAsync(allActiveFilter, 1, ct);
            var totalActiveListings = allActiveResult.Data?.TotalItems ?? latestListings.Count;
            var totalActiveSwaps = swapsResult.Data?.TotalItems ?? featuredSwaps.Count;
            var totalUsers = await _userManager.Users.CountAsync(ct);

            var model = new HomeIndexViewModel
            {
                Categories = categories,
                LatestListings = latestListings,
                FeaturedSwaps = featuredSwaps,
                TotalListingsCount = totalActiveListings,
                TotalSwapsCount = totalActiveSwaps,
                TotalUsersCount = totalUsers
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult HowItWorks()
        {
            return View();
        }

        public IActionResult TrustSafety()
        {
            return View();
        }

        public IActionResult CommunityRules()
        {
            return View();
        }

        public IActionResult StatusCodeHandler(int code)
        {
            switch (code)
            {
                case 404:
                    return View("~/Views/Shared/NotFound.cshtml");
                case 403:
                    return View("~/Views/Shared/AccessDenied.cshtml");
                default:
                    return View("~/Views/Shared/Error.cshtml", new ErrorViewModel
                    {
                        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
                    });
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View("~/Views/Shared/Error.cshtml", new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
