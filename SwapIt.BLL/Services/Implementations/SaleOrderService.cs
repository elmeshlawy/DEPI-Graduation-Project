using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Address;
using SwapIt.BLL.DTOs.Order;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class SaleOrderService : ISaleOrderService
    {
        private readonly IUnitOfWork _uow;
        private readonly IFeeCalculator _feeCalculator;
        private readonly IOrderLifecycleService _orderLifecycleService;
        private readonly INotificationService _notificationService;
        private readonly TimeProvider _timeProvider;

        public SaleOrderService(
            IUnitOfWork uow,
            IFeeCalculator feeCalculator,
            IOrderLifecycleService orderLifecycleService,
            INotificationService notificationService,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _feeCalculator = feeCalculator;
            _orderLifecycleService = orderLifecycleService;
            _notificationService = notificationService;
            _timeProvider = timeProvider;
        }

        public async Task<Result<CheckoutSummaryDto>> GetCheckoutSummaryAsync(Guid listingId, Guid buyerId, CancellationToken ct = default)
        {
            var listing = await _uow.Listings.Query()
                .Include(l => l.ListingImages)
                .Include(l => l.Owner)
                .FirstOrDefaultAsync(l => l.Id == listingId && !l.IsDeleted, ct);

            if (listing == null)
            {
                return Result.Fail<CheckoutSummaryDto>(ErrorCode.NotFound, "Listing not found.");
            }

            if (!ListingAvailabilityRules.CanBuy(listing, buyerId))
            {
                if (listing.OwnerId == buyerId)
                {
                    return Result.Fail<CheckoutSummaryDto>(ErrorCode.ValidationError, "You cannot purchase your own listing.");
                }
                return Result.Fail<CheckoutSummaryDto>(ErrorCode.InvalidOperation, "This item is not currently available for purchase.");
            }

            var hasActiveOrder = await _uow.Orders.HasActiveOrderForListingAsync(listingId, ct);
            if (hasActiveOrder)
            {
                return Result.Fail<CheckoutSummaryDto>(ErrorCode.Conflict, "This item is currently reserved or has a pending order.");
            }

            var feeSettings = await _uow.Settings.GetFeeSettingsAsync(ct);
            var itemPrice = listing.Price ?? 0m;
            var feeCalc = _feeCalculator.CalculateSaleDetails(itemPrice, feeSettings);

            var savedAddresses = await _uow.Addresses.GetByUserIdAsync(buyerId, ct);
            var addressDtos = savedAddresses.Select(a => new AddressDto
            {
                Id = a.Id,
                Label = a.Label,
                Street = a.Street,
                City = a.City,
                Governorate = a.Governorate,
                PhoneNumber = a.PhoneNumber,
                IsDefault = a.IsDefault
            }).ToList();

            var coverImage = listing.ListingImages
                .OrderBy(i => i.SortOrder)
                .Select(i => i.ImagePath)
                .FirstOrDefault();

            var summary = new CheckoutSummaryDto
            {
                ListingId = listing.Id,
                ListingTitle = listing.Title,
                ListingImagePath = coverImage,
                ItemPrice = itemPrice,
                ShippingFee = feeCalc.ShippingFee,
                SellerName = listing.Owner?.FullName ?? "Seller",
                SellerGovernorate = listing.Governorate,
                SavedAddresses = addressDtos
            };

            return Result.Ok(summary);
        }

        public async Task<Result<OrderConfirmationDto>> PlaceOrderAsync(PlaceSaleOrderDto dto, Guid buyerId, CancellationToken ct = default)
        {
            var listing = await _uow.Listings.Query(track: true)
                .Include(l => l.ListingImages)
                .Include(l => l.Owner)
                .FirstOrDefaultAsync(l => l.Id == dto.ListingId && !l.IsDeleted, ct);

            if (listing == null)
            {
                return Result.Fail<OrderConfirmationDto>(ErrorCode.NotFound, "Listing not found.");
            }

            if (!ListingAvailabilityRules.CanBuy(listing, buyerId))
            {
                if (listing.OwnerId == buyerId)
                {
                    return Result.Fail<OrderConfirmationDto>(ErrorCode.ValidationError, "You cannot purchase your own item.");
                }
                return Result.Fail<OrderConfirmationDto>(ErrorCode.InvalidOperation, "This item is no longer available for purchase.");
            }

            var hasActiveOrder = await _uow.Orders.HasActiveOrderForListingAsync(dto.ListingId, ct);
            if (hasActiveOrder)
            {
                return Result.Fail<OrderConfirmationDto>(ErrorCode.Conflict, "This item has already been reserved by another buyer.");
            }

            var address = await _uow.Addresses.GetByIdAsync(dto.DeliveryAddressId, ct);
            if (address == null || address.UserId != buyerId)
            {
                return Result.Fail<OrderConfirmationDto>(ErrorCode.ValidationError, "Selected delivery address was not found in your saved addresses.");
            }

            var feeSettings = await _uow.Settings.GetFeeSettingsAsync(ct);
            var itemPrice = listing.Price ?? 0m;
            var feeCalc = _feeCalculator.CalculateSaleDetails(itemPrice, feeSettings);

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var orderId = Guid.NewGuid();
            var orderNumber = OrderNumberGenerator.Generate(_timeProvider);

            var order = new Order
            {
                Id = orderId,
                OrderNumber = orderNumber,
                Status = OrderStatus.Pending,
                Type = OrderType.Sale,
                PaymentMethod = dto.PaymentMethod,
                PaymentStatus = dto.PaymentMethod == PaymentMethod.CashOnDelivery ? PaymentStatus.Unpaid : PaymentStatus.Paid,

                ItemPrice = itemPrice,
                CommissionPercent = feeCalc.CommissionPercent,
                CommissionAmount = feeCalc.CommissionAmount,
                ShippingFee = feeCalc.ShippingFee,
                TotalAmount = feeCalc.TotalAmount,

                DeliveryAddressLabel = address.Label,
                DeliveryStreet = address.Street,
                DeliveryCity = address.City,
                DeliveryGovernorate = address.Governorate,
                DeliveryPhoneNumber = address.PhoneNumber,

                CreatedAt = nowUtc
            };

            // OrderItem snapshot
            var coverImage = listing.ListingImages.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();
            var orderItem = new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = orderId,
                ListingId = listing.Id,
                TitleSnapshot = listing.Title,
                PriceSnapshot = itemPrice,
                FromUserId = listing.OwnerId,
                ToUserId = buyerId,
                IsActive = true
            };
            order.OrderItems.Add(orderItem);

            // OrderParties
            var buyerParty = new OrderParty
            {
                Id = Guid.NewGuid(),
                OrderId = orderId,
                UserId = buyerId,
                Role = PartyRole.Buyer,
                PlatformFee = 0,
                ShippingFee = feeCalc.ShippingFee,
                AmountToPay = feeCalc.TotalAmount,
                AmountToReceive = 0,
                AddressLabel = address.Label,
                Street = address.Street,
                City = address.City,
                Governorate = address.Governorate,
                PhoneNumber = address.PhoneNumber,
                DetailsConfirmed = true
            };
            order.OrderParties.Add(buyerParty);

            var sellerParty = new OrderParty
            {
                Id = Guid.NewGuid(),
                OrderId = orderId,
                UserId = listing.OwnerId,
                Role = PartyRole.Seller,
                PlatformFee = feeCalc.CommissionAmount,
                ShippingFee = 0,
                AmountToPay = 0,
                AmountToReceive = feeCalc.SellerEarnings,
                Governorate = listing.Governorate,
                DetailsConfirmed = false
            };
            order.OrderParties.Add(sellerParty);

            // Initial status history
            var history = new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = orderId,
                FromStatus = null,
                ToStatus = OrderStatus.Pending,
                Note = string.IsNullOrWhiteSpace(dto.Notes) ? "Order placed by buyer." : dto.Notes.Trim(),
                ChangedByUserId = buyerId,
                ChangedAt = nowUtc
            };
            order.OrderStatusHistories.Add(history);

            // Reserve listing
            listing.Status = ListingStatus.Reserved;

            // Notification for seller
            _notificationService.Create(
                listing.OwnerId,
                NotificationType.OrderPlaced,
                $"New Sale Order: {listing.Title}",
                $"Buyer has placed order #{orderNumber} for '{listing.Title}'. Please confirm or reject the order.",
                NotificationLinks.ResolveUrl(NotificationType.OrderPlaced, "Sale", orderId),
                orderId,
                "Sale");

            // Transactional atomic save
            var hasAmbientTx = _uow.HasActiveTransaction;
            if (!hasAmbientTx)
            {
                await _uow.BeginTransactionAsync(ct);
            }

            try
            {
                await _uow.Orders.AddAsync(order, ct);
                await _uow.SaveChangesAsync(ct);

                if (!hasAmbientTx)
                {
                    await _uow.CommitAsync(ct);
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                return Result.Fail<OrderConfirmationDto>(ErrorCode.Conflict, "This listing was modified by another user. Please refresh and try again.");
            }
            catch
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                throw;
            }

            var confirmationDto = new OrderConfirmationDto
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                ListingId = listing.Id,
                ListingTitle = listing.Title,
                ListingImagePath = coverImage,
                ItemPrice = itemPrice,
                ShippingFee = feeCalc.ShippingFee,
                TotalAmount = feeCalc.TotalAmount,
                PaymentMethod = order.PaymentMethod,
                DeliveryAddressSummary = $"{address.Street}, {address.City}, {address.Governorate}",
                CreatedAt = nowUtc
            };

            return Result.Ok(confirmationDto);
        }

        public async Task<Result<BuyerOrderDetailsDto>> GetBuyerOrderDetailsAsync(Guid orderId, Guid buyerId, CancellationToken ct = default)
        {
            var order = await _uow.Orders.GetBuyerOrderDetailsAsync(orderId, buyerId, ct);
            if (order == null)
            {
                return Result.Fail<BuyerOrderDetailsDto>(ErrorCode.NotFound, "Order not found.");
            }

            var item = order.OrderItems.FirstOrDefault();
            var sellerParty = order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Seller);
            var sellerUser = sellerParty?.User;

            var coverImage = item?.Listing?.ListingImages
                ?.OrderBy(i => i.SortOrder)
                ?.Select(i => i.ImagePath)
                ?.FirstOrDefault();

            var hasReviewed = await _uow.Reviews.HasUserReviewedOrderAsync(orderId, buyerId, ct);

            var histories = order.OrderStatusHistories
                .Where(h => h.Note == null || (!h.Note.StartsWith("[Admin Note]", StringComparison.Ordinal) &&
                                               !h.Note.StartsWith("[Internal Admin Note]", StringComparison.Ordinal)))
                .OrderBy(h => h.ChangedAt)
                .Select(h => new OrderStatusHistoryDto
                {
                    Id = h.Id,
                    FromStatus = h.FromStatus,
                    ToStatus = h.ToStatus,
                    Note = h.Note,
                    ChangedAt = h.ChangedAt,
                    ChangedByName = h.ChangedByUser?.FullName ?? "System"
                }).ToList();

            decimal sellerRating = 5.0m;
            if (sellerParty != null)
            {
                var (avg, _) = await _uow.Reviews.GetUserRatingStatsAsync(sellerParty.UserId, ct);
                sellerRating = avg > 0 ? avg : 5.0m;
            }

            var dto = new BuyerOrderDetailsDto
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                Status = order.Status,
                PaymentStatus = order.PaymentStatus,
                PaymentMethod = order.PaymentMethod,
                CreatedAt = order.CreatedAt,
                CompletedAt = order.CompletedAt,
                CancelReason = order.CancelReason,
                ProblemNote = order.ProblemNote,

                ListingId = item?.ListingId ?? Guid.Empty,
                TitleSnapshot = item?.TitleSnapshot ?? string.Empty,
                CoverImagePath = coverImage,
                PriceSnapshot = order.ItemPrice,
                ShippingFee = order.ShippingFee ?? 0m,
                TotalPaid = order.TotalAmount ?? 0m,

                CourierName = order.CourierName,
                TrackingNumber = order.TrackingNumber,
                ShippedAt = order.ShippedAt,
                DeliveredAt = order.DeliveredAt,

                // Privacy (BR-17): Name, governorate, rating only. No phone or street.
                SellerName = sellerUser?.FullName ?? "Seller",
                SellerGovernorate = sellerParty?.Governorate ?? order.DeliveryGovernorate ?? string.Empty,
                SellerRating = sellerRating,

                DeliveryAddress = $"{order.DeliveryStreet}, {order.DeliveryCity}",
                DeliveryGovernorate = order.DeliveryGovernorate ?? string.Empty,

                StatusHistories = histories,
                HasReviewed = hasReviewed
            };

            return Result.Ok(dto);
        }

        public async Task<Result<SellerOrderDetailsDto>> GetSellerOrderDetailsAsync(Guid orderId, Guid sellerId, CancellationToken ct = default)
        {
            var order = await _uow.Orders.GetSellerOrderDetailsAsync(orderId, sellerId, ct);
            if (order == null)
            {
                return Result.Fail<SellerOrderDetailsDto>(ErrorCode.NotFound, "Order not found.");
            }

            var item = order.OrderItems.FirstOrDefault();
            var buyerParty = order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Buyer);
            var buyerUser = buyerParty?.User;

            var coverImage = item?.Listing?.ListingImages
                ?.OrderBy(i => i.SortOrder)
                ?.Select(i => i.ImagePath)
                ?.FirstOrDefault();

            var itemPrice = order.ItemPrice ?? 0m;
            var commAmount = order.CommissionAmount ?? 0m;
            var netEarnings = itemPrice - commAmount;

            var histories = order.OrderStatusHistories
                .Where(h => h.Note == null || (!h.Note.StartsWith("[Admin Note]", StringComparison.Ordinal) &&
                                               !h.Note.StartsWith("[Internal Admin Note]", StringComparison.Ordinal)))
                .OrderBy(h => h.ChangedAt)
                .Select(h => new OrderStatusHistoryDto
                {
                    Id = h.Id,
                    FromStatus = h.FromStatus,
                    ToStatus = h.ToStatus,
                    Note = h.Note,
                    ChangedAt = h.ChangedAt,
                    ChangedByName = h.ChangedByUser?.FullName ?? "System"
                }).ToList();

            var dto = new SellerOrderDetailsDto
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                Status = order.Status,
                PaymentStatus = order.PaymentStatus,
                CreatedAt = order.CreatedAt,

                ListingId = item?.ListingId ?? Guid.Empty,
                TitleSnapshot = item?.TitleSnapshot ?? string.Empty,
                CoverImagePath = coverImage,
                ItemPrice = itemPrice,
                CommissionPercent = order.CommissionPercent ?? 0m,
                CommissionAmount = commAmount,
                NetEarnings = netEarnings,

                // Privacy (BR-17): Buyer Name and Governorate only
                BuyerName = buyerUser?.FullName ?? "Buyer",
                BuyerGovernorate = order.DeliveryGovernorate ?? buyerParty?.Governorate ?? string.Empty,

                CourierName = order.CourierName,
                TrackingNumber = order.TrackingNumber,
                ShippedAt = order.ShippedAt,
                DeliveredAt = order.DeliveredAt,

                StatusHistories = histories
            };

            return Result.Ok(dto);
        }

        public async Task<Result<PagedResult<BuyerOrderSummaryDto>>> GetMyPurchasesPagedAsync(Guid buyerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            var (orders, totalCount) = await _uow.Orders.GetMyPurchasesPagedAsync(buyerId, status, page, pageSize, ct);

            var items = orders.Select(o =>
            {
                var item = o.OrderItems.FirstOrDefault();
                var cover = item?.Listing?.ListingImages
                    ?.OrderBy(i => i.SortOrder)
                    ?.Select(i => i.ImagePath)
                    ?.FirstOrDefault();

                return new BuyerOrderSummaryDto
                {
                    OrderId = o.Id,
                    OrderNumber = o.OrderNumber,
                    ListingId = item?.ListingId ?? Guid.Empty,
                    TitleSnapshot = item?.TitleSnapshot ?? string.Empty,
                    CoverImagePath = cover,
                    PriceSnapshot = o.ItemPrice,
                    ShippingFee = o.ShippingFee ?? 0m,
                    TotalPaid = o.TotalAmount ?? 0m,
                    Status = o.Status,
                    PaymentStatus = o.PaymentStatus,
                    CourierName = o.CourierName,
                    TrackingNumber = o.TrackingNumber,
                    CreatedAt = o.CreatedAt
                };
            }).ToList();

            var paged = new PagedResult<BuyerOrderSummaryDto>(items, totalCount, page, pageSize);
            return Result.Ok(paged);
        }

        public async Task<Result<(PagedResult<SellerOrderSummaryDto> PagedOrders, decimal TotalNetEarnings)>> GetMySalesPagedAsync(Guid sellerId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            var (orders, totalCount) = await _uow.Orders.GetMySalesPagedAsync(sellerId, status, page, pageSize, ct);

            var items = orders.Select(o =>
            {
                var item = o.OrderItems.FirstOrDefault();
                var buyerParty = o.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Buyer);
                var cover = item?.Listing?.ListingImages
                    ?.OrderBy(i => i.SortOrder)
                    ?.Select(i => i.ImagePath)
                    ?.FirstOrDefault();

                var itemPrice = o.ItemPrice ?? 0m;
                var comm = o.CommissionAmount ?? 0m;

                return new SellerOrderSummaryDto
                {
                    OrderId = o.Id,
                    OrderNumber = o.OrderNumber,
                    ListingId = item?.ListingId ?? Guid.Empty,
                    TitleSnapshot = item?.TitleSnapshot ?? string.Empty,
                    CoverImagePath = cover,
                    ItemPrice = itemPrice,
                    CommissionPercent = o.CommissionPercent ?? 0m,
                    CommissionAmount = comm,
                    NetEarnings = itemPrice - comm,
                    Status = o.Status,
                    BuyerName = buyerParty?.User?.FullName ?? "Buyer",
                    CreatedAt = o.CreatedAt
                };
            }).ToList();

            // Total Net Earnings across all completed sales for this seller
            var allCompletedSales = await _uow.Orders.Query()
                .Where(o => o.OrderParties.Any(p => p.UserId == sellerId && p.Role == PartyRole.Seller) &&
                            o.Status == OrderStatus.Completed)
                .Select(o => new { Price = o.ItemPrice ?? 0m, Comm = o.CommissionAmount ?? 0m })
                .ToListAsync(ct);

            var totalNet = allCompletedSales.Sum(s => s.Price - s.Comm);
            var paged = new PagedResult<SellerOrderSummaryDto>(items, totalCount, page, pageSize);

            return Result.Ok((paged, totalNet));
        }

        public async Task<Result> SellerConfirmOrderAsync(Guid orderId, Guid sellerId, CancellationToken ct = default)
        {
            return await _orderLifecycleService.TransitionStatusAsync(
                orderId,
                OrderStatus.Confirmed,
                sellerId,
                "Seller",
                note: "Order confirmed by seller.",
                ct: ct);
        }

        public async Task<Result> SellerRejectOrderAsync(Guid orderId, Guid sellerId, string? reason, CancellationToken ct = default)
        {
            return await _orderLifecycleService.TransitionStatusAsync(
                orderId,
                OrderStatus.Cancelled,
                sellerId,
                "Seller",
                cancelReason: string.IsNullOrWhiteSpace(reason) ? "Rejected by seller." : reason.Trim(),
                ct: ct);
        }

        public async Task<Result> BuyerCancelOrderAsync(Guid orderId, Guid buyerId, string? reason, CancellationToken ct = default)
        {
            return await _orderLifecycleService.TransitionStatusAsync(
                orderId,
                OrderStatus.Cancelled,
                buyerId,
                "Buyer",
                cancelReason: string.IsNullOrWhiteSpace(reason) ? "Cancelled by buyer." : reason.Trim(),
                ct: ct);
        }

        public async Task<Result> BuyerConfirmReceiptAsync(Guid orderId, Guid buyerId, CancellationToken ct = default)
        {
            return await _orderLifecycleService.TransitionStatusAsync(
                orderId,
                OrderStatus.Completed,
                buyerId,
                "Buyer",
                note: "Buyer confirmed item receipt.",
                ct: ct);
        }

        public async Task<Result> BuyerReportProblemAsync(Guid orderId, Guid buyerId, string note, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(note) || note.Trim().Length > 500)
            {
                return Result.Fail(ErrorCode.ValidationError, "Enter a problem description of up to 500 characters.");
            }

            var order = await _uow.Orders.Query(track: true).FirstOrDefaultAsync(o => o.Id == orderId &&
                o.Type == OrderType.Sale && o.OrderParties.Any(p => p.UserId == buyerId && p.Role == PartyRole.Buyer), ct);
            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            order.ProblemNote = note.Trim();

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var history = new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                FromStatus = order.Status,
                ToStatus = order.Status,
                Note = "Buyer reported a problem with the order.",
                ChangedByUserId = buyerId,
                ChangedAt = nowUtc
            };
            await _uow.Repository<OrderStatusHistory>().AddAsync(history, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }
    }
}
