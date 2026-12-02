using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Address;
using SwapIt.BLL.DTOs.Order;
using SwapIt.BLL.DTOs.Swap;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class SwapOrderService : ISwapOrderService
    {
        private readonly IUnitOfWork _uow;
        private readonly IOrderLifecycleService _orderLifecycleService;
        private readonly INotificationService _notificationService;
        private readonly TimeProvider _timeProvider;

        public SwapOrderService(
            IUnitOfWork uow,
            IOrderLifecycleService orderLifecycleService,
            INotificationService notificationService,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _orderLifecycleService = orderLifecycleService;
            _notificationService = notificationService;
            _timeProvider = timeProvider;
        }

        public async Task<Result<SwapOrderConfirmContextDto>> GetSwapOrderConfirmContextAsync(Guid orderId, Guid userId, CancellationToken ct = default)
        {
            var order = await _uow.SwapOrders.GetSwapOrderForConfirmationAsync(orderId, userId, track: false, ct);
            if (order == null)
            {
                return Result.Fail<SwapOrderConfirmContextDto>(ErrorCode.NotFound, "Swap order not found.");
            }

            return await BuildConfirmContextAsync(order, userId, ct);
        }

        public async Task<Result<SwapOrderConfirmContextDto>> GetSwapOrderConfirmContextByProposalAsync(Guid proposalId, Guid userId, CancellationToken ct = default)
        {
            var order = await _uow.SwapOrders.GetSwapOrderByProposalIdAsync(proposalId, userId, ct);
            if (order == null)
            {
                return Result.Fail<SwapOrderConfirmContextDto>(ErrorCode.NotFound, "Swap order not found.");
            }

            return await BuildConfirmContextAsync(order, userId, ct);
        }

        private async Task<Result<SwapOrderConfirmContextDto>> BuildConfirmContextAsync(Order order, Guid userId, CancellationToken ct)
        {
            var myParty = order.OrderParties.FirstOrDefault(p => p.UserId == userId);
            var otherParty = order.OrderParties.FirstOrDefault(p => p.UserId != userId);

            if (myParty == null)
            {
                return Result.Fail<SwapOrderConfirmContextDto>(ErrorCode.NotFound, "Swap order party record not found.");
            }

            var myItem = order.OrderItems.FirstOrDefault(i => i.FromUserId == userId);
            var otherItem = order.OrderItems.FirstOrDefault(i => i.FromUserId != userId);

            var myItemCover = myItem?.Listing?.ListingImages?.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();
            var otherItemCover = otherItem?.Listing?.ListingImages?.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();

            var savedAddresses = await _uow.Addresses.GetByUserIdAsync(userId, ct);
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

            var cashTopUp = order.CashTopUp ?? 0m;
            // Proposer pays top-up (+), Owner receives top-up (-)
            var effectiveCashTopUp = myParty.Role == PartyRole.Proposer ? cashTopUp : -cashTopUp;

            decimal otherRating = 5.0m;
            if (otherParty != null)
            {
                var (avg, _) = await _uow.Reviews.GetUserRatingStatsAsync(otherParty.UserId, ct);
                otherRating = avg > 0 ? avg : 5.0m;
            }

            var dto = new SwapOrderConfirmContextDto
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                MyRole = myParty.Role,

                MyItemTitle = myItem?.TitleSnapshot ?? string.Empty,
                MyItemImagePath = myItemCover,

                OtherItemTitle = otherItem?.TitleSnapshot ?? string.Empty,
                OtherItemImagePath = otherItemCover,

                OtherUserName = otherParty?.User?.FullName ?? "Other Party",
                OtherUserRating = otherRating,

                MyConfirmed = myParty.DetailsConfirmed,
                OtherPartyConfirmed = otherParty?.DetailsConfirmed ?? false,

                SwapPlatformFee = myParty.PlatformFee,
                ShippingFee = 0m, // Shipping is included in swap fee
                CashTopUp = effectiveCashTopUp,
                TotalAmountToPay = myParty.AmountToPay,
                TotalAmountToReceive = myParty.AmountToReceive,

                SavedAddresses = addressDtos
            };

            return Result.Ok(dto);
        }

        public async Task<Result> ConfirmSwapOrderDetailsAsync(ConfirmSwapOrderDto dto, Guid userId, CancellationToken ct = default)
        {
            var order = await _uow.SwapOrders.GetSwapOrderForConfirmationAsync(dto.OrderId, userId, track: true, ct);
            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Swap order not found.");
            }

            if (order.Status != OrderStatus.AwaitingConfirmation)
            {
                return Result.Fail(ErrorCode.InvalidOperation, $"Cannot confirm details for an order in '{order.Status}' status.");
            }

            var address = await _uow.Addresses.GetByIdAsync(dto.DeliveryAddressId, ct);
            if (address == null || address.UserId != userId)
            {
                return Result.Fail(ErrorCode.ValidationError, "Selected delivery address was not found in your saved addresses.");
            }

            var myParty = order.OrderParties.FirstOrDefault(p => p.UserId == userId);
            if (myParty == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Party record not found.");
            }

            if (myParty.DetailsConfirmed)
                return Result.Ok();

            myParty.AddressLabel = address.Label;
            myParty.Street = address.Street;
            myParty.City = address.City;
            myParty.Governorate = address.Governorate;
            myParty.PhoneNumber = address.PhoneNumber;
            myParty.DetailsConfirmed = true;

            var otherParty = order.OrderParties.FirstOrDefault(p => p.UserId != userId);
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

            // If BOTH parties have confirmed details -> transition order to Confirmed
            if (otherParty != null && otherParty.DetailsConfirmed)
            {

                order.PaymentMethod = dto.PaymentMethod;

                var history = new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    FromStatus = order.Status,
                    ToStatus = OrderStatus.Confirmed,
                    Note = "Both parties confirmed delivery details and swap terms. Ready for dispatch.",
                    ChangedByUserId = userId,
                    ChangedAt = nowUtc
                };
                await _uow.Repository<OrderStatusHistory>().AddAsync(history, ct);
                order.Status = OrderStatus.Confirmed;

                _notificationService.Create(
                    userId,
                    NotificationType.SwapDetailsConfirmed,
                    "Swap Confirmed!",
                    $"Both parties have confirmed details for Swap #{order.OrderNumber}. The order is now confirmed.",
                    NotificationLinks.ResolveUrl(NotificationType.SwapDetailsConfirmed, "SwapOrder", order.Id),
                    order.Id,
                    "SwapOrder");

                _notificationService.Create(
                    otherParty.UserId,
                    NotificationType.SwapDetailsConfirmed,
                    "Swap Confirmed!",
                    $"Both parties have confirmed details for Swap #{order.OrderNumber}. The order is now confirmed.",
                    NotificationLinks.ResolveUrl(NotificationType.SwapDetailsConfirmed, "SwapOrder", order.Id),
                    order.Id,
                    "SwapOrder");
            }
            else
            {
                // Only this party confirmed so far
                var history = new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    FromStatus = order.Status,
                    ToStatus = order.Status,
                    Note = $"Party '{myParty.User?.FullName ?? "User"}' confirmed delivery details.",
                    ChangedByUserId = userId,
                    ChangedAt = nowUtc
                };
                await _uow.Repository<OrderStatusHistory>().AddAsync(history, ct);

                if (otherParty != null)
                {
                    _notificationService.Create(
                        otherParty.UserId,
                        NotificationType.OrderStatusChanged,
                        $"Swap #{order.OrderNumber} Update",
                        "The other party has confirmed their delivery details. Please confirm yours to finalize the swap.",
                        NotificationLinks.ResolveUrl(NotificationType.ProposalAccepted, "SwapOrder", order.Id),
                        order.Id,
                        "SwapOrder");
                }
            }

            return await SaveConfirmationAsync(order, ct);
        }

        public async Task<Result<SwapOrderDetailsDto>> GetSwapOrderDetailsAsync(Guid orderId, Guid userId, CancellationToken ct = default)
        {
            var order = await _uow.SwapOrders.GetSwapOrderDetailsAsync(orderId, userId, ct);
            if (order == null)
            {
                return Result.Fail<SwapOrderDetailsDto>(ErrorCode.NotFound, "Swap order not found.");
            }

            var myParty = order.OrderParties.FirstOrDefault(p => p.UserId == userId);
            var otherParty = order.OrderParties.FirstOrDefault(p => p.UserId != userId);

            var myItem = order.OrderItems.FirstOrDefault(i => i.FromUserId == userId);
            var otherItem = order.OrderItems.FirstOrDefault(i => i.FromUserId != userId);

            var myCover = myItem?.Listing?.ListingImages?.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();
            var otherCover = otherItem?.Listing?.ListingImages?.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();

            var hasReviewed = await _uow.Reviews.HasUserReviewedOrderAsync(orderId, userId, ct);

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

            decimal otherRating = 5.0m;
            if (otherParty != null)
            {
                var (avg, _) = await _uow.Reviews.GetUserRatingStatsAsync(otherParty.UserId, ct);
                otherRating = avg > 0 ? avg : 5.0m;
            }

            var dto = new SwapOrderDetailsDto
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                Status = order.Status,
                CreatedAt = order.CreatedAt,
                CompletedAt = order.CompletedAt,

                MyItem = new SwapOrderItemDto
                {
                    Id = myItem?.Id ?? Guid.Empty,
                    ListingId = myItem?.ListingId ?? Guid.Empty,
                    TitleSnapshot = myItem?.TitleSnapshot ?? string.Empty,
                    PriceSnapshot = myItem?.PriceSnapshot,
                    ImagePath = myCover,
                    CourierName = myItem?.CourierName ?? order.CourierName,
                    TrackingNumber = myItem?.TrackingNumber ?? order.TrackingNumber,
                    ShippedAt = myItem?.ShippedAt ?? order.ShippedAt,
                    DeliveredAt = myItem?.DeliveredAt ?? order.DeliveredAt
                },
                OtherItem = new SwapOrderItemDto
                {
                    Id = otherItem?.Id ?? Guid.Empty,
                    ListingId = otherItem?.ListingId ?? Guid.Empty,
                    TitleSnapshot = otherItem?.TitleSnapshot ?? string.Empty,
                    PriceSnapshot = otherItem?.PriceSnapshot,
                    ImagePath = otherCover,
                    CourierName = otherItem?.CourierName ?? order.CourierName,
                    TrackingNumber = otherItem?.TrackingNumber ?? order.TrackingNumber,
                    ShippedAt = otherItem?.ShippedAt ?? order.ShippedAt,
                    DeliveredAt = otherItem?.DeliveredAt ?? order.DeliveredAt
                },

                MyItemImagePath = myCover,
                OtherItemImagePath = otherCover,

                // Privacy (BR-17): Other user's name, rating, governorate only. No phone or street.
                OtherUserName = otherParty?.User?.FullName ?? "Other Party",
                OtherUserGovernorate = otherParty?.Governorate ?? string.Empty,
                OtherUserRating = otherRating,

                MyConfirmed = myParty?.DetailsConfirmed ?? false,
                OtherPartyConfirmed = otherParty?.DetailsConfirmed ?? false,

                MyReceiptConfirmed = myParty?.ReceiptConfirmed ?? false,
                OtherReceiptConfirmed = otherParty?.ReceiptConfirmed ?? false,

                CourierName = order.CourierName,
                TrackingNumber = order.TrackingNumber,
                ShippedAt = order.ShippedAt,
                DeliveredAt = order.DeliveredAt,

                StatusHistories = histories,
                HasReviewed = hasReviewed
            };

            return Result.Ok(dto);
        }

        public async Task<Result> ConfirmSwapReceiptAsync(Guid orderId, Guid userId, CancellationToken ct = default)
        {
            var order = await _uow.SwapOrders.Query(track: true)
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Listing)
                .Include(o => o.OrderStatusHistories)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.Type == OrderType.Swap && o.OrderParties.Any(p => p.UserId == userId), ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Swap order not found.");
            }

            if (order.Status != OrderStatus.Delivered)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "You can only confirm item receipt after the order is marked as delivered.");
            }

            var myParty = order.OrderParties.FirstOrDefault(p => p.UserId == userId);
            if (myParty == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Party record not found.");
            }

            if (myParty.ReceiptConfirmed)
            {
                return Result.Ok();
            }

            myParty.ReceiptConfirmed = true;
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var otherParty = order.OrderParties.FirstOrDefault(p => p.UserId != userId);

            // If BOTH parties have confirmed receipt -> complete order
            if (otherParty != null && otherParty.ReceiptConfirmed)
            {
                return await _orderLifecycleService.TransitionStatusAsync(
                    order.Id,
                    OrderStatus.Completed,
                    userId,
                    "SwapParty",
                    note: "Both parties confirmed receipt of their swapped items. Swap completed.",
                    ct: ct);
            }
            else
            {
                var history = new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    FromStatus = order.Status,
                    ToStatus = order.Status,
                    Note = $"Party '{myParty.User?.FullName ?? "User"}' confirmed receipt of item.",
                    ChangedByUserId = userId,
                    ChangedAt = nowUtc
                };
                await _uow.Repository<OrderStatusHistory>().AddAsync(history, ct);

                if (otherParty != null)
                {
                    _notificationService.Create(
                        otherParty.UserId,
                        NotificationType.OrderStatusChanged,
                        $"Swap #{order.OrderNumber} Update",
                        "The other party has confirmed receiving their item. Please confirm receipt once yours arrives.",
                        NotificationLinks.ResolveUrl(NotificationType.OrderDelivered, "SwapOrder", order.Id),
                        order.Id,
                        "SwapOrder");
                }

                return await SaveConfirmationAsync(order, ct);
            }
        }

        private async Task<Result> SaveConfirmationAsync(Order order, CancellationToken ct)
        {
            // Both parties can submit at once. Include the order's rowversion in the update
            // even when only one party changed and the overall status stayed the same.
            _uow.SwapOrders.MarkConfirmationChanged(order);
            try
            {
                await _uow.SaveChangesAsync(ct);
                return Result.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result.Fail(ErrorCode.Conflict, "The order changed. Refresh and confirm again.");
            }
        }

        public async Task<Result> CancelSwapOrderAsync(Guid orderId, Guid userId, string? reason, CancellationToken ct = default)
        {
            return await _orderLifecycleService.TransitionStatusAsync(
                orderId,
                OrderStatus.Cancelled,
                userId,
                "SwapParty",
                cancelReason: string.IsNullOrWhiteSpace(reason) ? "Cancelled by party." : reason.Trim(),
                ct: ct);
        }
    }
}
