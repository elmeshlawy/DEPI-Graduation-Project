using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Address;
using SwapIt.BLL.DTOs.Order;
using SwapIt.BLL.DTOs.Wallet;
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
        private readonly IAddressService _addressService;
        private readonly IWalletService _walletService;

        public OrdersController(
            ISaleOrderService saleOrderService,
            IReviewService reviewService,
            IAddressService addressService,
            IWalletService walletService)
        {
            _saleOrderService = saleOrderService;
            _reviewService = reviewService;
            _addressService = addressService;
            _walletService = walletService;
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
                WalletBalance = summary.WalletBalance,
                SellerName = summary.SellerName,
                SellerGovernorate = summary.SellerGovernorate,
                SavedAddresses = addresses,
                SelectedAddressId = defaultAddress?.Id ?? Guid.Empty
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(CheckoutViewModel model, CancellationToken ct)
        {
            if (model.PaymentMethod.HasValue && model.PaymentMethod.Value != PaymentMethod.Wallet)
            {
                ModelState.AddModelError(string.Empty, "Wallet is the only supported payment method. Cash on Delivery and card payments are not accepted.");
            }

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
                Notes = model.Notes?.Trim()
            };

            var res = await _saleOrderService.PlaceOrderAsync(placeDto, CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                AddErrors(res);
                await ReloadCheckoutSummaryAsync(model, ct);
                return View(model);
            }

            TempData["Success"] = $"Purchase placed (#{res.Data.OrderNumber})! Wallet debited EGP {res.Data.TotalAmount:N2}. Waiting for seller confirmation.";
            return RedirectToAction(nameof(Details), new { id = res.Data.OrderId });
        }

        [HttpGet]
        public IActionResult Confirmation(Guid id)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Details), new { id });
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
            return await RenderUnifiedTransactionAsync(id, ct);
        }

        [HttpGet]
        public async Task<IActionResult> Transaction(Guid id, CancellationToken ct)
        {
            return await RenderUnifiedTransactionAsync(id, ct);
        }

        private async Task<IActionResult> RenderUnifiedTransactionAsync(Guid id, CancellationToken ct)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var buyerRes = await _saleOrderService.GetBuyerOrderDetailsAsync(id, CurrentUserId, ct);
            if (buyerRes.IsSuccess && buyerRes.Data != null)
            {
                var hasReviewedRes = await _reviewService.HasUserReviewedOrderAsync(id, CurrentUserId, ct);
                return View("Transaction", buyerRes.Data.ToTransactionViewModel(hasReviewedRes.Data));
            }

            var sellerRes = await _saleOrderService.GetSellerOrderDetailsAsync(id, CurrentUserId, ct);
            if (sellerRes.IsSuccess && sellerRes.Data != null)
            {
                return View("Transaction", sellerRes.Data.ToTransactionViewModel());
            }

            return NotFound();
        }

        [HttpGet]
        public async Task<IActionResult> TransactionState(Guid id, CancellationToken ct)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var buyerRes = await _saleOrderService.GetBuyerOrderDetailsAsync(id, CurrentUserId, ct);
            if (buyerRes.IsSuccess && buyerRes.Data != null)
            {
                var d = buyerRes.Data;
                return Json(new
                {
                    status = d.Status.ToString(),
                    paymentStatus = d.PaymentStatus.ToString(),
                    buyerReceiptConfirmed = d.ReceiptConfirmed,
                    courierName = d.CourierName,
                    trackingNumber = d.TrackingNumber
                });
            }

            var sellerRes = await _saleOrderService.GetSellerOrderDetailsAsync(id, CurrentUserId, ct);
            if (sellerRes.IsSuccess && sellerRes.Data != null)
            {
                var s = sellerRes.Data;
                return Json(new
                {
                    status = s.Status.ToString(),
                    paymentStatus = s.PaymentStatus.ToString(),
                    buyerReceiptConfirmed = s.BuyerReceiptConfirmed,
                    courierName = s.CourierName,
                    trackingNumber = s.TrackingNumber
                });
            }

            return NotFound();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid id, [FromForm] string? cancelReason = null, CancellationToken ct = default)
        {
            var res = await _saleOrderService.BuyerCancelOrderAsync(id, CurrentUserId, cancelReason, ct);
            return HandleResult(res, "Order cancelled and wallet payment refunded.", "Details", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceipt(Guid id, CancellationToken ct)
        {
            var res = await _saleOrderService.BuyerConfirmReceiptAsync(id, CurrentUserId, ct);
            return HandleResult(res, "Item receipt confirmed! Seller net proceeds have been settled.", "Details", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordLateReceipt(Guid id, CancellationToken ct)
        {
            var res = await _saleOrderService.RecordLateSaleReceiptAsync(id, CurrentUserId, ct);
            return HandleResult(res, "Late receipt confirmation recorded and audited.", "Details", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportProblem(Guid id, [FromForm] string problemNote, CancellationToken ct)
        {
            var res = await _saleOrderService.BuyerReportProblemAsync(id, CurrentUserId, problemNote, ct);
            return HandleResult(res, "Problem reported to customer support.", "Details", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAddressInline(AddressFormViewModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .ToList();
                return Json(new { success = false, message = errors.FirstOrDefault() ?? "Please check the address fields.", errors });
            }

            var dto = new AddressDto
            {
                Label = model.Label.Trim(),
                Governorate = model.Governorate.Trim(),
                City = model.City.Trim(),
                Street = model.Street.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                IsDefault = model.IsDefault
            };

            var res = await _addressService.CreateAsync(CurrentUserId, dto, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return Json(new { success = false, message = res.Message, errors = new[] { res.Message } });
            }

            var created = res.Data;
            return Json(new
            {
                success = true,
                address = new
                {
                    id = created.Id,
                    label = created.Label,
                    governorate = created.Governorate,
                    city = created.City,
                    street = created.Street,
                    phoneNumber = created.PhoneNumber,
                    isDefault = created.IsDefault
                }
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TopUpInline(Guid listingId, string testCardId, decimal amount, string? idempotencyKey, CancellationToken ct = default)
        {
            if (listingId == Guid.Empty)
            {
                return Json(new { success = false, message = "Listing not specified." });
            }

            var summaryRes = await _saleOrderService.GetCheckoutSummaryAsync(listingId, CurrentUserId, ct);
            if (!summaryRes.IsSuccess || summaryRes.Data == null)
            {
                return Json(new { success = false, message = summaryRes.Message });
            }

            var topUpRes = await _walletService.TopUpFromCardAsync(CurrentUserId, new WalletCardOperationDto
            {
                TestCardId = testCardId,
                Amount = amount,
                IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.NewGuid().ToString("N") : idempotencyKey.Trim()
            }, ct);

            if (!topUpRes.IsSuccess)
            {
                return Json(new { success = false, message = topUpRes.Message });
            }

            var newBalance = topUpRes.Value.NewBalance;
            var totalDue = summaryRes.Data.TotalAmount;
            var shortfall = Math.Max(0m, totalDue - newBalance);

            return Json(new
            {
                success = true,
                message = $"Added EGP {amount:N2} to your wallet. Available balance: EGP {newBalance:N2}. Click 'Pay with Wallet' to confirm payment.",
                newBalance,
                totalDue,
                shortfall,
                hasSufficientFunds = newBalance >= totalDue
            });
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
                model.WalletBalance = summaryRes.Data.WalletBalance;
                model.SellerName = summaryRes.Data.SellerName;
                model.SellerGovernorate = summaryRes.Data.SellerGovernorate;
                model.SavedAddresses = summaryRes.Data.SavedAddresses.Select(a => a.ToEntity()).ToList();
            }
        }
    }
}
