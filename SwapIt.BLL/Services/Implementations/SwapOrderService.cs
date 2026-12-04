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
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class SwapOrderService : ISwapOrderService
    {
        private readonly IUnitOfWork _uow;
        private readonly IOrderLifecycleService _orderLifecycleService;
        private readonly INotificationService _notificationService;
        private readonly IWalletService _walletService;
        private readonly TimeProvider _timeProvider;

        public SwapOrderService(
            IUnitOfWork uow,
            IOrderLifecycleService orderLifecycleService,
            INotificationService notificationService,
            IWalletService walletService,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _orderLifecycleService = orderLifecycleService;
            _notificationService = notificationService;
            _walletService = walletService;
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

            var (orderDirection, _) = PriceDifferenceRules.Resolve(order);
            var effectiveCashTopUp = ComputeEffectiveCashTopUp(myParty);

            decimal otherRating = 5.0m;
            if (otherParty != null)
            {
                var (avg, _) = await _uow.Reviews.GetUserRatingStatsAsync(otherParty.UserId, ct);
                otherRating = avg > 0 ? avg : 5.0m;
            }

            var wallet = await _walletService.EnsureWalletAsync(userId, ct);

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
                PriceDifferenceDirection = orderDirection,
                CashTopUp = effectiveCashTopUp,
                TotalAmountToPay = myParty.AmountToPay,
                TotalAmountToReceive = myParty.AmountToReceive,
                WalletBalance = wallet.Balance,

                SavedAddresses = addressDtos
            };

            return Result.Ok(dto);
        }

        public async Task<Result> ConfirmSwapOrderDetailsAsync(ConfirmSwapOrderDto dto, Guid userId, CancellationToken ct = default)
        {
            if (dto.PaymentMethod.HasValue && dto.PaymentMethod.Value != PaymentMethod.Wallet)
            {
                return Result.Fail(
                    ErrorCode.ValidationError,
                    "Wallet is the only supported payment method for swap orders. Cash and direct card payments are not accepted.");
            }

            var hasAmbientTx = _uow.HasActiveTransaction;
            if (!hasAmbientTx)
            {
                await _uow.BeginTransactionAsync(ct);
            }

            try
            {
                var order = await _uow.SwapOrders.GetSwapOrderForConfirmationAsync(dto.OrderId, userId, track: true, ct);
                if (order == null)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail(ErrorCode.NotFound, "Swap order not found.");
                }

                if (order.Status != OrderStatus.AwaitingConfirmation)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail(ErrorCode.InvalidOperation, $"Cannot confirm details for an order in '{order.Status}' status.");
                }

                var address = await _uow.Addresses.GetByIdAsync(dto.DeliveryAddressId, ct);
                if (address == null || address.UserId != userId)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail(ErrorCode.ValidationError, "Selected delivery address was not found in your saved addresses.");
                }

                var myParty = order.OrderParties.FirstOrDefault(p => p.UserId == userId);
                if (myParty == null)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail(ErrorCode.NotFound, "Party record not found.");
                }

                if (myParty.DetailsConfirmed)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Ok();
                }

                var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
                var amountDue = Math.Round(myParty.AmountToPay, 2, MidpointRounding.AwayFromZero);

                order.PaymentMethod = PaymentMethod.Wallet;

                if (amountDue > 0m)
                {
                    var wallet = await _uow.Wallets.GetByUserIdAsync(userId, track: true, ct);
                    if (wallet == null)
                    {
                        wallet = new Wallet
                        {
                            Id = Guid.NewGuid(),
                            UserId = userId,
                            Balance = 0m,
                            CreatedAt = nowUtc,
                            UpdatedAt = nowUtc
                        };
                        await _uow.Wallets.AddAsync(wallet, ct);
                    }

                    var existingPayment = await _uow.Wallets.GetSucceededOrderTransactionAsync(
                        wallet.Id, order.Id, WalletTransactionType.PurchasePayment, ct);

                    if (existingPayment == null)
                    {
                        if (wallet.Balance < amountDue)
                        {
                            var shortfall = Math.Round(amountDue - wallet.Balance, 2, MidpointRounding.AwayFromZero);
                            if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                            return Result.Fail(
                                ErrorCode.ValidationError,
                                $"Insufficient wallet balance. Shortfall: EGP {shortfall:N2}. Please top up your wallet and try again.");
                        }

                        wallet.Balance = Math.Round(wallet.Balance - amountDue, 2, MidpointRounding.AwayFromZero);
                        wallet.UpdatedAt = nowUtc;

                        var desc = (order.CashTopUp ?? 0m) > 0m && amountDue > Math.Round(myParty.PlatformFee, 2, MidpointRounding.AwayFromZero)
                            ? $"Swap fee and price difference for order #{order.OrderNumber}"
                            : $"Swap fee for order #{order.OrderNumber}";

                        var walletTx = new WalletTransaction
                        {
                            Id = Guid.NewGuid(),
                            WalletId = wallet.Id,
                            Type = WalletTransactionType.PurchasePayment,
                            Status = WalletTransactionStatus.Succeeded,
                            Amount = amountDue,
                            BalanceAfter = wallet.Balance,
                            Reference = $"WLT-SWP-{nowUtc:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}",
                            IdempotencyKey = $"ORDER:{order.Id}:Wallet:{wallet.Id}:PurchasePayment",
                            OrderId = order.Id,
                            Description = desc,
                            CreatedAt = nowUtc
                        };
                        await _uow.Wallets.AddTransactionAsync(walletTx, ct);
                    }
                }

                myParty.AddressLabel = address.Label;
                myParty.Street = address.Street;
                myParty.City = address.City;
                myParty.Governorate = address.Governorate;
                myParty.PhoneNumber = address.PhoneNumber;
                myParty.DetailsConfirmed = true;

                var otherParty = order.OrderParties.FirstOrDefault(p => p.UserId != userId);

                // Transition to Confirmed ONLY after both parties have paid and confirmed
                if (otherParty != null && otherParty.DetailsConfirmed)
                {
                    order.Status = OrderStatus.Confirmed;
                    order.PaymentStatus = PaymentStatus.Paid;

                    var history = new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = order.Id,
                        FromStatus = OrderStatus.AwaitingConfirmation,
                        ToStatus = OrderStatus.Confirmed,
                        Note = "Both parties paid via wallet and confirmed delivery details. Ready for dispatch.",
                        ChangedByUserId = userId,
                        ChangedAt = nowUtc
                    };
                    await _uow.Repository<OrderStatusHistory>().AddAsync(history, ct);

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
                    var history = new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = order.Id,
                        FromStatus = order.Status,
                        ToStatus = order.Status,
                        Note = $"Party '{myParty.User?.FullName ?? "User"}' paid via wallet and confirmed delivery details.",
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
                            "The other party has paid and confirmed their delivery details. Please confirm yours to finalize the swap.",
                            NotificationLinks.ResolveUrl(NotificationType.ProposalAccepted, "SwapOrder", order.Id),
                            order.Id,
                            "SwapOrder");
                    }
                }

                _uow.SwapOrders.MarkConfirmationChanged(order);
                await _uow.SaveChangesAsync(ct);

                if (!hasAmbientTx)
                {
                    await _uow.CommitAsync(ct);
                }

                return Result.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                return Result.Fail(ErrorCode.Conflict, "The order or your wallet changed concurrently. Refresh and try again.");
            }
            catch
            {
                if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                throw;
            }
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

            var wallet = await _walletService.EnsureWalletAsync(userId, ct);
            var (orderDirection, _) = PriceDifferenceRules.Resolve(order);
            var effectiveCashTopUp = myParty != null ? ComputeEffectiveCashTopUp(myParty) : 0m;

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

            var paidTx = await _uow.Wallets.GetSucceededOrderTransactionAsync(wallet.Id, order.Id, WalletTransactionType.PurchasePayment, ct);
            var creditedTx = await _uow.Wallets.GetSucceededOrderTransactionAsync(wallet.Id, order.Id, WalletTransactionType.SaleProceeds, ct);
            var refundedTx = await _uow.Wallets.GetSucceededOrderTransactionAsync(wallet.Id, order.Id, WalletTransactionType.Refund, ct);

            var dto = new SwapOrderDetailsDto
            {
                OrderId = order.Id,
                ProposalId = order.SwapProposalId,
                OrderNumber = order.OrderNumber,
                Status = order.Status,
                MyRole = myParty?.Role ?? PartyRole.Proposer,
                PaymentMethod = order.PaymentMethod,
                PaymentStatus = order.PaymentStatus,
                CancelReason = order.CancelReason,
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

                SwapPlatformFee = myParty?.PlatformFee ?? 0m,
                PriceDifferenceDirection = orderDirection,
                CashTopUp = effectiveCashTopUp,
                TotalAmountToPay = myParty?.AmountToPay ?? 0m,
                TotalAmountToReceive = myParty?.AmountToReceive ?? 0m,
                WalletBalance = wallet.Balance,
                WalletPaidAmount = paidTx?.Amount ?? 0m,
                WalletCreditedAmount = creditedTx?.Amount ?? 0m,
                WalletRefundedAmount = refundedTx?.Amount ?? 0m,
                SavedAddresses = addressDtos,

                CourierName = order.CourierName,
                TrackingNumber = order.TrackingNumber,
                ShippedAt = order.ShippedAt,
                DeliveredAt = order.DeliveredAt,

                StatusHistories = histories,
                HasReviewed = hasReviewed
            };

            return Result.Ok(dto);
        }

        private static decimal ComputeEffectiveCashTopUp(OrderParty party)
        {
            if (party.AmountToReceive > 0m)
            {
                return -party.AmountToReceive;
            }
            if (party.AmountToPay > party.PlatformFee)
            {
                return Math.Round(party.AmountToPay - party.PlatformFee, 2, MidpointRounding.AwayFromZero);
            }
            return 0m;
        }

        public async Task<Result> ConfirmSwapReceiptAsync(Guid orderId, Guid userId, CancellationToken ct = default)
        {
            const int maxAttempts = 3;
            var hasAmbientTx = _uow.HasActiveTransaction;

            for (var attempt = 0; attempt < maxAttempts; attempt++)
            {
                var ownTx = !hasAmbientTx;
                if (ownTx)
                {
                    await _uow.BeginTransactionAsync(ct);
                }

                try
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
                        if (ownTx) await _uow.RollbackAsync(ct);
                        return Result.Fail(ErrorCode.NotFound, "Swap order not found.");
                    }

                    if (order.Status != OrderStatus.Delivered)
                    {
                        if (ownTx) await _uow.RollbackAsync(ct);
                        return Result.Fail(ErrorCode.InvalidOperation, "You can only confirm item receipt after the order is marked as delivered.");
                    }

                    var myParty = order.OrderParties.FirstOrDefault(p => p.UserId == userId);
                    if (myParty == null)
                    {
                        if (ownTx) await _uow.RollbackAsync(ct);
                        return Result.Fail(ErrorCode.NotFound, "Party record not found.");
                    }

                    var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
                    var otherParty = order.OrderParties.FirstOrDefault(p => p.UserId != userId);

                    if (myParty.ReceiptConfirmed && (otherParty == null || !otherParty.ReceiptConfirmed))
                    {
                        if (ownTx) await _uow.RollbackAsync(ct);
                        return Result.Ok();
                    }

                    var wasAlreadyMyConfirmed = myParty.ReceiptConfirmed;
                    myParty.ReceiptConfirmed = true;

                    Result saveResult;
                    // Record 2nd party acknowledgment and complete atomically inside the same transaction
                    if (otherParty != null && otherParty.ReceiptConfirmed)
                    {
                        saveResult = await _orderLifecycleService.TransitionStatusAsync(
                            order.Id,
                            OrderStatus.Completed,
                            userId,
                            "SwapParty",
                            note: "Both parties confirmed receipt of their swapped items. Swap completed.",
                            ct: ct);
                    }
                    else
                    {
                        if (!wasAlreadyMyConfirmed)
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
                        }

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

                        saveResult = await SaveConfirmationAsync(order, ct);
                    }

                    if (saveResult.IsSuccess)
                    {
                        if (ownTx) await _uow.CommitAsync(ct);
                        return saveResult;
                    }

                    if (ownTx) await _uow.RollbackAsync(ct);

                    if (saveResult.ErrorCode != ErrorCode.Conflict ||
                        hasAmbientTx ||
                        attempt == maxAttempts - 1)
                    {
                        return saveResult;
                    }

                    _uow.ClearChangeTracker();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (ownTx) await _uow.RollbackAsync(ct);
                    if (hasAmbientTx || attempt == maxAttempts - 1)
                    {
                        return Result.Fail(ErrorCode.Conflict, "The order changed. Refresh and confirm again.");
                    }
                    _uow.ClearChangeTracker();
                }
                catch
                {
                    if (ownTx) await _uow.RollbackAsync(ct);
                    throw;
                }
            }

            return Result.Fail(ErrorCode.Conflict, "The order changed. Refresh and confirm again.");
        }

        public async Task<Result> RecordLateSwapReceiptAsync(Guid orderId, Guid userId, CancellationToken ct = default)
        {
            var order = await _uow.SwapOrders.Query(track: true)
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderStatusHistories)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.Type == OrderType.Swap && o.OrderParties.Any(p => p.UserId == userId), ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Swap order not found.");
            }

            if (order.Status != OrderStatus.Completed)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "Late receipt acknowledgment is only available for already completed swap orders.");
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

            var history = new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                FromStatus = OrderStatus.Completed,
                ToStatus = OrderStatus.Completed,
                Note = $"[Late Acknowledgment] Party '{myParty.User?.FullName ?? "Participant"}' recorded item receipt on previously completed swap.",
                ChangedByUserId = userId,
                ChangedAt = nowUtc
            };
            await _uow.Repository<OrderStatusHistory>().AddAsync(history, ct);

            return await SaveConfirmationAsync(order, ct);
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
