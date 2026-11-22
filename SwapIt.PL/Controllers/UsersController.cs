using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.DTOs.User;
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
    public class UsersController : BaseController
    {
        private readonly IUserProfileService _userProfileService;

        public UsersController(IUserProfileService userProfileService)
        {
            _userProfileService = userProfileService;
        }

        [HttpGet]
        public async Task<IActionResult> Profile(Guid id, CancellationToken ct)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var res = await _userProfileService.GetPublicProfileAsync(id, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return NotFound();
            }

            var activeListings = (res.Data.ActiveListings ?? Array.Empty<ListingCardDto>())
                .Select(l => l.ToEntity())
                .ToList();

            var reviews = (res.Data.Reviews ?? Array.Empty<PublicReviewDto>())
                .Select(r => new Review
                {
                    Id = r.Id,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    Reviewer = new ApplicationUser { FullName = r.ReviewerName }
                })
                .ToList();

            var model = new PublicUserProfileViewModel
            {
                User = new ApplicationUser
                {
                    Id = res.Data.UserId,
                    FullName = res.Data.FullName,
                    AvatarPath = res.Data.AvatarPath,
                    CreatedAt = res.Data.MemberSince
                },
                Rating = res.Data.Rating,
                ReviewCount = res.Data.ReviewCount,
                ActiveListings = activeListings,
                Reviews = reviews,
                Governorate = res.Data.Governorate
            };

            return View(model);
        }
    }
}
