using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Trust;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    [Authorize(Roles = "User")]
    public class ReviewsController : BaseController
    {
        private readonly IReviewService _reviewService;
        private readonly ISwapOrderService _swapOrderService;
        private readonly ILogger<ReviewsController> _logger;

        public ReviewsController(
            IReviewService reviewService,
            ISwapOrderService swapOrderService,
            ILogger<ReviewsController> logger)
        {
            _reviewService = reviewService;
            _swapOrderService = swapOrderService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Create(Guid orderId, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _reviewService.GetReviewContextAsync(orderId, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                if (result.ErrorCode == ErrorCode.NotFound)
                {
                    return NotFound();
                }

                HandleFailure(result);
                return RedirectToAction("MyPurchases", "Orders");
            }

            var swapCheck = await _swapOrderService.GetSwapOrderDetailsAsync(orderId, CurrentUserId, ct);
            ViewBag.IsSwap = swapCheck.IsSuccess;

            var vm = result.Value.ToViewModel();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReviewFormViewModel model, CancellationToken ct = default)
        {
            if (model.OrderId == Guid.Empty)
            {
                return NotFound();
            }

            var swapCheck = await _swapOrderService.GetSwapOrderDetailsAsync(model.OrderId, CurrentUserId, ct);
            ViewBag.IsSwap = swapCheck.IsSuccess;

            if (!ModelState.IsValid)
            {
                var contextResult = await _reviewService.GetReviewContextAsync(model.OrderId, CurrentUserId, ct);
                if (contextResult.IsSuccess)
                {
                    var vm = contextResult.Value.ToViewModel();
                    vm.Rating = model.Rating;
                    vm.Comment = model.Comment;
                    return View(vm);
                }

                return View(model);
            }

            var dto = new CreateReviewDto
            {
                OrderId = model.OrderId,
                Rating = model.Rating,
                Comment = model.Comment
            };

            var result = await _reviewService.CreateReviewAsync(dto, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                var contextResult = await _reviewService.GetReviewContextAsync(model.OrderId, CurrentUserId, ct);
                if (contextResult.IsSuccess)
                {
                    var vm = contextResult.Value.ToViewModel();
                    vm.Rating = model.Rating;
                    vm.Comment = model.Comment;
                    return View(vm);
                }

                return View(model);
            }

            TempData["Success"] = "Thank you for your review! Your feedback helps keep the community safe and trustworthy.";
            if (swapCheck.IsSuccess)
            {
                return RedirectToAction("Details", "SwapOrders", new { id = model.OrderId });
            }

            return RedirectToAction("Details", "Orders", new { id = model.OrderId });
        }
    }
}
