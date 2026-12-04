using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Common;
using SwapIt.BLL.Services.Interfaces;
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
    [Authorize(Roles = "User")]
    public class SalesController : BaseController
    {
        private readonly ISaleOrderService _saleOrderService;
        private readonly IOrderLifecycleService _orderLifecycleService;
        private readonly ILogger<SalesController> _logger;

        public SalesController(
            ISaleOrderService saleOrderService,
            IOrderLifecycleService orderLifecycleService,
            ILogger<SalesController> logger)
        {
            _saleOrderService = saleOrderService;
            _orderLifecycleService = orderLifecycleService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> MySales(string? status = "all", int page = 1, CancellationToken ct = default)
        {
            OrderStatus? filterStatus = status?.ToLowerInvariant() switch
            {
                "pending" => OrderStatus.Pending,
                "confirmed" => OrderStatus.Confirmed,
                "shipped" => OrderStatus.Shipped,
                "delivered" => OrderStatus.Delivered,
                "completed" => OrderStatus.Completed,
                "cancelled" => OrderStatus.Cancelled,
                _ => null
            };

            var result = await _saleOrderService.GetMySalesPagedAsync(CurrentUserId, filterStatus, page, 10, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View("MySales", new MySalesViewModel
                {
                    ActiveTab = status ?? "all"
                });
            }

            var vm = new MySalesViewModel
            {
                Orders = result.Value.PagedOrders.Items.Select(x => x.ToViewModel()).ToList(),
                TotalNetEarnings = result.Value.TotalNetEarnings,
                ActiveTab = string.IsNullOrWhiteSpace(status) ? "all" : status.ToLowerInvariant(),
                Pagination = new PaginationViewModel
                {
                    CurrentPage = result.Value.PagedOrders.CurrentPage,
                    TotalPages = result.Value.PagedOrders.TotalPages,
                    TotalItems = result.Value.PagedOrders.TotalItems,
                    PageSize = result.Value.PagedOrders.PageSize,
                    RouteValues = new Dictionary<string, string>
                    {
                        ["status"] = status ?? "all"
                    }
                }
            };

            return View("MySales", vm);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _saleOrderService.GetSellerOrderDetailsAsync(id, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                if (result.ErrorCode == ErrorCode.NotFound)
                {
                    return NotFound();
                }

                HandleFailure(result);
                return RedirectToAction(nameof(MySales));
            }

            var vm = result.Value.ToTransactionViewModel();
            return View("~/Views/Orders/Transaction.cshtml", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _saleOrderService.SellerConfirmOrderAsync(id, CurrentUserId, ct);
            return HandleResult(
                result,
                "Order confirmed successfully! Prepare the item for courier pickup.",
                () => RedirectToAction(nameof(Details), new { id }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(Guid id, string? reason, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _saleOrderService.SellerRejectOrderAsync(id, CurrentUserId, reason, ct);
            return HandleResult(
                result,
                "Order has been rejected and the listing is active again.",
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

            var finalReason = string.IsNullOrWhiteSpace(cancelReason) ? "Cancelled by seller" : cancelReason;
            var result = await _orderLifecycleService.TransitionStatusAsync(
                id,
                OrderStatus.Cancelled,
                CurrentUserId,
                "Seller",
                cancelReason: finalReason,
                ct: ct);

            return HandleResult(
                result,
                "Order has been cancelled.",
                () => RedirectToAction(nameof(Details), new { id }));
        }
    }
}
