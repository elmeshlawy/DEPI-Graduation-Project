using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Swap;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    [Authorize(Roles = "User")]
    public class SwapOrdersController : BaseController
    {
        private readonly ISwapOrderService _swapOrderService;
        private readonly IReviewService _reviewService;
        private readonly ILogger<SwapOrdersController> _logger;

        public SwapOrdersController(
            ISwapOrderService swapOrderService,
            IReviewService reviewService,
            ILogger<SwapOrdersController> logger)
        {
            _swapOrderService = swapOrderService;
            _reviewService = reviewService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Confirm(Guid? id, Guid? proposalId, CancellationToken ct = default)
        {
            Result<SwapOrderConfirmContextDto> result;

            if (id.HasValue && id.Value != Guid.Empty)
            {
                result = await _swapOrderService.GetSwapOrderConfirmContextAsync(id.Value, CurrentUserId, ct);
            }
            else if (proposalId.HasValue && proposalId.Value != Guid.Empty)
            {
                result = await _swapOrderService.GetSwapOrderConfirmContextByProposalAsync(proposalId.Value, CurrentUserId, ct);
            }
            else
            {
                return NotFound();
            }

            if (!result.IsSuccess)
            {
                if (result.ErrorCode == ErrorCode.NotFound)
                {
                    return NotFound();
                }

                HandleFailure(result);
                return RedirectToAction("Index", "Swaps");
            }

            var vm = result.Value.ToViewModel();

            if (vm.SelectedAddressId == Guid.Empty && vm.SavedAddresses.Any())
            {
                var defaultAddr = vm.SavedAddresses.FirstOrDefault(a => a.IsDefault) ?? vm.SavedAddresses.First();
                vm.SelectedAddressId = defaultAddr.Id;
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(SwapOrderConfirmViewModel model, CancellationToken ct = default)
        {
            if (model.OrderId == Guid.Empty)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var contextResult = await _swapOrderService.GetSwapOrderConfirmContextAsync(model.OrderId, CurrentUserId, ct);
                if (contextResult.IsSuccess)
                {
                    var vm = contextResult.Value.ToViewModel();
                    vm.SelectedAddressId = model.SelectedAddressId;
                    vm.PaymentMethod = model.PaymentMethod;
                    return View(vm);
                }

                return View(model);
            }

            var dto = new ConfirmSwapOrderDto
            {
                OrderId = model.OrderId,
                DeliveryAddressId = model.SelectedAddressId,
                PaymentMethod = model.PaymentMethod
            };

            var result = await _swapOrderService.ConfirmSwapOrderDetailsAsync(dto, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                var contextResult = await _swapOrderService.GetSwapOrderConfirmContextAsync(model.OrderId, CurrentUserId, ct);
                if (contextResult.IsSuccess)
                {
                    var vm = contextResult.Value.ToViewModel();
                    vm.SelectedAddressId = model.SelectedAddressId;
                    vm.PaymentMethod = model.PaymentMethod;
                    return View(vm);
                }

                return View(model);
            }

            TempData["Success"] = "You have successfully confirmed this swap order!";
            return RedirectToAction(nameof(Details), new { id = model.OrderId });
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapOrderService.GetSwapOrderDetailsAsync(id, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                if (result.ErrorCode == ErrorCode.NotFound)
                {
                    return NotFound();
                }

                HandleFailure(result);
                return RedirectToAction("Index", "Swaps");
            }

            var vm = result.Value.ToViewModel();

            var reviewResult = await _reviewService.HasUserReviewedOrderAsync(id, CurrentUserId, ct);
            if (reviewResult.IsSuccess)
            {
                vm.HasReviewed = reviewResult.Value;
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceipt(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapOrderService.ConfirmSwapReceiptAsync(id, CurrentUserId, ct);
            return HandleResult(
                result,
                "Receipt confirmed! Thank you for using SwapIt.",
                () => RedirectToAction(nameof(Details), new { id }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid id, string? cancelReason, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var finalReason = string.IsNullOrWhiteSpace(cancelReason) ? "Cancelled by user" : cancelReason;
            var result = await _swapOrderService.CancelSwapOrderAsync(id, CurrentUserId, finalReason, ct);
            return HandleResult(
                result,
                "Swap order has been cancelled.",
                () => RedirectToAction(nameof(Details), new { id }));
        }
    }
}
