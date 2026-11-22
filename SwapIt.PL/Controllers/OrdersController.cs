using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Order;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    [Authorize(Roles = "User")]
    public class OrdersController : BaseController
    {
        private readonly ISaleOrderService _saleOrderService;
        private readonly IReviewService _reviewService;

        public OrdersController(ISaleOrderService saleOrderService, IReviewService reviewService)
        {
            _saleOrderService = saleOrderService;
            _reviewService = reviewService;
        }

        [HttpGet]
        public async Task<IActionResult> Checkout(Guid listingId, CancellationToken ct)
        {
            if (listingId == Guid.Empty)
            {
                return NotFound();
            }

            var res = await _saleOrderService.GetCheckoutSummaryAsync(listingId, CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return HandleFailure(res, "Details", "Listings", new { id = listingId });
            }

            var summary = res.Data;
            var addresses = summary.SavedAddresses.Select(a => a.ToEntity()).ToList();
            var defaultAddress = addresses.FirstOrDefault(a => a.IsDefault) ?? addresses.FirstOrDefault();

            var model = new CheckoutViewModel
            {
                ListingId = summary.ListingId,
                ListingTitle = summary.ListingTitle,
                ListingImagePath = summary.ListingImagePath,
                ItemPrice = summary.ItemPrice,
                ShippingFee = summary.ShippingFee,
                SellerName = summary.SellerName,
                SellerGovernorate = summary.SellerGovernorate,
                SavedAddresses = addresses,
                SelectedAddressId = defaultAddress?.Id ?? Guid.Empty,
                PaymentMethod = PaymentMethod.CashOnDelivery
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(CheckoutViewModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                await ReloadCheckoutSummaryAsync(model, ct);
                return View(model);
            }

            var placeDto = new PlaceSaleOrderDto
            {
                ListingId = model.ListingId,
                DeliveryAddressId = model.SelectedAddressId,
                PaymentMethod = model.PaymentMethod,
                CardNumber = model.CardNumber,
                CardExpiry = model.CardExpiry,
                CardCvv = model.CardCvv,
                Notes = model.Notes?.Trim()
            };

            var res = await _saleOrderService.PlaceOrderAsync(placeDto, CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                AddErrors(res);
                await ReloadCheckoutSummaryAsync(model, ct);
                return View(model);
            }

            TempData["Success"] = "Order placed successfully!";
            return RedirectToAction("Confirmation", new { id = res.Data.OrderId });
        }

        [HttpGet]
        public async Task<IActionResult> Confirmation(Guid id, CancellationToken ct)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var res = await _saleOrderService.GetBuyerOrderDetailsAsync(id, CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return NotFound();
            }

            var order = res.Data;
            var model = new OrderConfirmationViewModel
            {
                OrderId = order.OrderId,
                OrderNumber = order.OrderNumber,
                ListingId = order.ListingId,
                ListingTitle = order.TitleSnapshot,
                ListingImagePath = order.CoverImagePath,
                ItemPrice = order.PriceSnapshot ?? 0m,
                ShippingFee = order.ShippingFee,
                TotalAmount = order.TotalPaid,
                PaymentMethod = order.PaymentMethod,
                DeliveryAddressSummary = $"{order.DeliveryAddress}, {order.DeliveryGovernorate}",
                CreatedAt = order.CreatedAt
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> MyPurchases([FromQuery] string? status = null, [FromQuery] int page = 1, CancellationToken ct = default)
        {
            OrderStatus? orderStatus = null;
            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<OrderStatus>(status, true, out var parsed))
            {
                orderStatus = parsed;
            }

            var p = Math.Max(1, page);
            var res = await _saleOrderService.GetMyPurchasesPagedAsync(CurrentUserId, orderStatus, p, 10, ct);
            if (!res.IsSuccess)
            {
                return HandleFailure(res, "Index", "Home");
            }

            var items = (res.Data?.Items ?? Array.Empty<BuyerOrderSummaryDto>())
                .Select(o => o.ToViewModel())
                .ToList();

            var totalCount = res.Data?.TotalCount ?? 0;

            var model = new MyPurchasesViewModel
            {
                Orders = items,
                Pagination = new PaginationViewModel
                {
                    Page = p,
                    PageSize = 10,
                    TotalItems = totalCount
                }
            };

            return View(model);
        }

        [ActionName("Purchases")]
        [HttpGet]
        public IActionResult Purchases() => RedirectToAction("MyPurchases");

        [HttpGet]
        public async Task<IActionResult> Details(Guid id, CancellationToken ct)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var res = await _saleOrderService.GetBuyerOrderDetailsAsync(id, CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return NotFound();
            }

            var order = res.Data;
            var hasReviewedRes = await _reviewService.HasUserReviewedOrderAsync(id, CurrentUserId, ct);

            var model = new BuyerOrderDetailsViewModel
            {
                OrderId = order.OrderId,
                OrderNumber = order.OrderNumber,
                Status = order.Status,
                PaymentStatus = order.PaymentStatus,
                PaymentMethod = order.PaymentMethod,
                CreatedAt = order.CreatedAt,
                CompletedAt = order.CompletedAt,
                CancelReason = order.CancelReason,
                ListingId = order.ListingId,
                TitleSnapshot = order.TitleSnapshot,
                CoverImagePath = order.CoverImagePath,
                PriceSnapshot = order.PriceSnapshot,
                ShippingFee = order.ShippingFee,
                TotalPaid = order.TotalPaid,
                CourierName = order.CourierName,
                TrackingNumber = order.TrackingNumber,
                ShippedAt = order.ShippedAt,
                DeliveredAt = order.DeliveredAt,
                SellerName = order.SellerName,
                SellerGovernorate = order.SellerGovernorate,
                SellerRating = order.SellerRating,
                DeliveryAddress = order.DeliveryAddress,
                DeliveryGovernorate = order.DeliveryGovernorate,
                StatusHistories = order.StatusHistories.Select(h => h.ToEntity()).ToList(),
                HasReviewed = hasReviewedRes.Data
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(Guid id, [FromForm] string? cancelReason = null, CancellationToken ct = default)
        {
            var res = await _saleOrderService.BuyerCancelOrderAsync(id, CurrentUserId, cancelReason, ct);
            return HandleResult(res, "Order cancelled.", "Details", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmReceipt(Guid id, CancellationToken ct)
        {
            var res = await _saleOrderService.BuyerConfirmReceiptAsync(id, CurrentUserId, ct);
            return HandleResult(res, "Item receipt confirmed. Thank you!", "Details", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> ReportProblem(Guid id, [FromForm] string problemNote, CancellationToken ct)
        {
            var res = await _saleOrderService.BuyerReportProblemAsync(id, CurrentUserId, problemNote, ct);
            return HandleResult(res, "Problem reported to customer support.", "Details", new { id });
        }

        private async Task ReloadCheckoutSummaryAsync(CheckoutViewModel model, CancellationToken ct)
        {
            var summaryRes = await _saleOrderService.GetCheckoutSummaryAsync(model.ListingId, CurrentUserId, ct);
            if (summaryRes.IsSuccess && summaryRes.Data != null)
            {
                model.ListingTitle = summaryRes.Data.ListingTitle;
                model.ListingImagePath = summaryRes.Data.ListingImagePath;
                model.ItemPrice = summaryRes.Data.ItemPrice;
                model.ShippingFee = summaryRes.Data.ShippingFee;
                model.SellerName = summaryRes.Data.SellerName;
                model.SellerGovernorate = summaryRes.Data.SellerGovernorate;
                model.SavedAddresses = summaryRes.Data.SavedAddresses.Select(a => a.ToEntity()).ToList();
            }
        }
    }
}
