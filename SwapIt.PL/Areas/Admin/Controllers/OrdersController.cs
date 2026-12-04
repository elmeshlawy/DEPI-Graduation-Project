using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models.Enums;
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
    public class OrdersController : AdminBaseController
    {
        private readonly IAdminOrderService _adminOrderService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(
            IAdminOrderService adminOrderService,
            ILogger<OrdersController> logger)
        {
            _adminOrderService = adminOrderService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] AdminOrdersFilterViewModel filter, CancellationToken ct = default)
        {
            filter ??= new AdminOrdersFilterViewModel();

            var filterDto = new AdminOrderFilterDto
            {
                Search = filter.Search,
                Type = filter.Type,
                Status = filter.Status,
                PaymentStatus = filter.PaymentStatus,
                FromDate = filter.FromDate,
                ToDate = filter.ToDate,
                SortBy = filter.SortBy ?? "newest",
                Page = filter.Page < 1 ? 1 : filter.Page,
                PageSize = 15
            };

            var result = await _adminOrderService.GetOrdersAsync(CurrentUserId, filterDto, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(new AdminOrdersIndexViewModel { Filter = filter });
            }

            var paged = result.Value;
            var routeValues = new Dictionary<string, string>();
            if (!string.IsNullOrWhiteSpace(filter.Search)) routeValues["search"] = filter.Search;
            if (filter.Type.HasValue) routeValues["type"] = filter.Type.Value.ToString();
            if (filter.Status.HasValue) routeValues["status"] = filter.Status.Value.ToString();
            if (filter.PaymentStatus.HasValue) routeValues["paymentStatus"] = filter.PaymentStatus.Value.ToString();
            if (filter.FromDate.HasValue) routeValues["fromDate"] = filter.FromDate.Value.ToString("yyyy-MM-dd");
            if (filter.ToDate.HasValue) routeValues["toDate"] = filter.ToDate.Value.ToString("yyyy-MM-dd");
            if (!string.IsNullOrWhiteSpace(filter.SortBy)) routeValues["sortBy"] = filter.SortBy;

            var vm = new AdminOrdersIndexViewModel
            {
                Filter = filter,
                Orders = paged.Items.Select(o => o.ToViewModel()).ToList(),
                TotalOrders = paged.TotalCount,
                Pagination = new PaginationViewModel
                {
                    CurrentPage = paged.Page,
                    TotalPages = paged.TotalPages,
                    TotalItems = paged.TotalCount,
                    PageSize = paged.PageSize,
                    Action = nameof(Index),
                    Controller = "Orders",
                    RouteValues = routeValues
                }
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv([FromQuery] AdminOrdersFilterViewModel filter, CancellationToken ct = default)
        {
            filter ??= new AdminOrdersFilterViewModel();

            var filterDto = new AdminOrderFilterDto
            {
                Search = filter.Search,
                Type = filter.Type,
                Status = filter.Status,
                PaymentStatus = filter.PaymentStatus,
                FromDate = filter.FromDate,
                ToDate = filter.ToDate,
                SortBy = filter.SortBy ?? "newest",
                Page = 1,
                PageSize = int.MaxValue
            };

            var result = await _adminOrderService.ExportOrdersCsvAsync(CurrentUserId, filterDto, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return RedirectToAction(nameof(Index), filter);
            }

            return File(result.Value.FileBytes, "text/csv; charset=utf-8", result.Value.FileName);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _adminOrderService.GetOrderDetailsAsync(CurrentUserId, id, ct);
            if (!result.IsSuccess)
            {
                if (result.ErrorCode == ErrorCode.NotFound)
                {
                    return NotFound();
                }

                HandleFailure(result);
                return RedirectToAction(nameof(Index));
            }

            return View(result.Value.ToViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(Guid orderId, OrderStatus newStatus, string? statusNote, string? returnUrl, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            _logger.LogInformation("Admin {AdminId} updating status of order {OrderId} to {NewStatus}", CurrentUserId, orderId, newStatus);

            var result = await _adminOrderService.UpdateStatusAsync(CurrentUserId, orderId, newStatus, statusNote, ct: ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = $"Order status transitioned to {newStatus} successfully.";
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Details), new { id = orderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePaymentStatus(Guid orderId, PaymentStatus newPaymentStatus, string? returnUrl, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            _logger.LogInformation("Admin {AdminId} updating payment status of order {OrderId} to {NewPaymentStatus}", CurrentUserId, orderId, newPaymentStatus);

            var result = await _adminOrderService.UpdatePaymentStatusAsync(CurrentUserId, orderId, newPaymentStatus, ct: ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = $"Payment status updated to {newPaymentStatus} successfully.";
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Details), new { id = orderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Dispatch(Guid orderId, string? courierName, string? trackingNumber, string? returnUrl, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            if (!CourierCatalog.TryNormalize(courierName, out var normalizedCourier))
            {
                ModelState.AddModelError(nameof(AdminOrderDetailsViewModel.CourierName), "Please select an approved courier (Bosta, Aramex, or Mylerz).");
            }

            if (string.IsNullOrWhiteSpace(trackingNumber) || trackingNumber.Trim().Length < 2 || trackingNumber.Trim().Length > 100)
            {
                ModelState.AddModelError(nameof(AdminOrderDetailsViewModel.TrackingNumber), "Tracking number is required (2 to 100 characters).");
            }

            if (!ModelState.IsValid)
            {
                return await RedisplayDetailsWithShippingDraftAsync(orderId, courierName, trackingNumber, ct);
            }

            _logger.LogInformation("Admin {AdminId} dispatching order {OrderId} via {Courier} / {Tracking}", CurrentUserId, orderId, normalizedCourier, trackingNumber!.Trim());

            var result = await _adminOrderService.DispatchOrderAsync(CurrentUserId, orderId, normalizedCourier, trackingNumber.Trim(), ct: ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return await RedisplayDetailsWithShippingDraftAsync(orderId, courierName, trackingNumber, ct);
            }

            TempData["Success"] = $"Shipping details saved and order marked as Shipped via {normalizedCourier}.";
            return RedirectToLocalOrFallback(returnUrl, nameof(Details), new { id = orderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkDelivered(Guid orderId, string? returnUrl, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _adminOrderService.UpdateStatusAsync(CurrentUserId, orderId, OrderStatus.Delivered, "Marked as delivered by admin.", ct: ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = "Order marked as Delivered. Participants can now confirm receipt.";
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Details), new { id = orderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCourierInfo(Guid orderId, string? courierName, string? trackingNumber, string? returnUrl, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            if (!CourierCatalog.TryNormalize(courierName, out var normalizedCourier))
            {
                ModelState.AddModelError(nameof(AdminOrderDetailsViewModel.CourierName), "Please select an approved courier (Bosta, Aramex, or Mylerz).");
            }

            if (string.IsNullOrWhiteSpace(trackingNumber) || trackingNumber.Trim().Length < 2 || trackingNumber.Trim().Length > 100)
            {
                ModelState.AddModelError(nameof(AdminOrderDetailsViewModel.TrackingNumber), "Tracking number is required (2 to 100 characters).");
            }

            if (!ModelState.IsValid)
            {
                return await RedisplayDetailsWithShippingDraftAsync(orderId, courierName, trackingNumber, ct);
            }

            _logger.LogInformation("Admin {AdminId} updating courier for order {OrderId}: {Courier} / {Tracking}", CurrentUserId, orderId, normalizedCourier, trackingNumber!.Trim());

            var result = await _adminOrderService.UpdateCourierInfoAsync(CurrentUserId, orderId, normalizedCourier, trackingNumber.Trim(), ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return await RedisplayDetailsWithShippingDraftAsync(orderId, courierName, trackingNumber, ct);
            }

            TempData["Success"] = "Courier and tracking details saved successfully.";
            return RedirectToLocalOrFallback(returnUrl, nameof(Details), new { id = orderId });
        }

        private async Task<IActionResult> RedisplayDetailsWithShippingDraftAsync(Guid orderId, string? courierName, string? trackingNumber, CancellationToken ct)
        {
            var detailsResult = await _adminOrderService.GetOrderDetailsAsync(CurrentUserId, orderId, ct);
            if (!detailsResult.IsSuccess)
            {
                HandleFailure(detailsResult);
                return RedirectToAction(nameof(Index));
            }

            var vm = detailsResult.Value.ToViewModel();
            vm.CourierName = courierName;
            vm.TrackingNumber = trackingNumber;
            return View(nameof(Details), vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddNote(Guid orderId, string note, string? returnUrl, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            _logger.LogInformation("Admin {AdminId} adding internal note to order {OrderId}", CurrentUserId, orderId);

            var result = await _adminOrderService.AddInternalNoteAsync(CurrentUserId, orderId, note, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = "Internal note added to order timeline.";
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Details), new { id = orderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid orderId, string cancelReason, string? returnUrl, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            _logger.LogInformation("Admin {AdminId} cancelling order {OrderId}. Reason: {Reason}", CurrentUserId, orderId, cancelReason);

            var result = await _adminOrderService.CancelOrderAsync(CurrentUserId, orderId, cancelReason, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = "Order cancelled successfully and reserved listings released.";
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Details), new { id = orderId });
        }
    }
}
