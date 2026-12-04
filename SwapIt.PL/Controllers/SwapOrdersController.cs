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
            if (id.HasValue && id.Value != Guid.Empty)
            {
                return RedirectToAction("Deal", "Swaps", new { orderId = id.Value });
            }

            if (proposalId.HasValue && proposalId.Value != Guid.Empty)
            {
                var res = await _swapOrderService.GetSwapOrderConfirmContextByProposalAsync(proposalId.Value, CurrentUserId, ct);
                if (res.IsSuccess)
                {
                    return RedirectToAction("Deal", "Swaps", new { orderId = res.Value.OrderId });
                }

                return RedirectToAction("Deal", "Swaps", new { proposalId = proposalId.Value });
            }

            return NotFound();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(SwapOrderConfirmViewModel model, CancellationToken ct = default)
        {
            if (model.OrderId == Guid.Empty)
            {
                return NotFound();
            }

            if (model.PaymentMethod.HasValue && model.PaymentMethod.Value != DAL.Models.Enums.PaymentMethod.Wallet)
            {
                ModelState.AddModelError(string.Empty, "Wallet is the only supported payment method for swap orders. Cash and direct card payments are not accepted.");
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
                    ?? "Please select a valid delivery address.";
                return RedirectToAction("Deal", "Swaps", new { orderId = model.OrderId });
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
                return RedirectToAction("Deal", "Swaps", new { orderId = model.OrderId });
            }

            TempData["Success"] = "Wallet payment processed and swap details confirmed!";
            return RedirectToAction("Deal", "Swaps", new { orderId = model.OrderId });
        }

        [HttpGet]
        public IActionResult Details(Guid id)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            return RedirectToAction("Deal", "Swaps", new { orderId = id });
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
                () => RedirectToAction("Deal", "Swaps", new { orderId = id }));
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
                () => RedirectToAction("Deal", "Swaps", new { orderId = id }));
        }
    }
}
