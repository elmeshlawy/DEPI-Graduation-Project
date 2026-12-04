using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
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
    public class OrderLifecycleService : IOrderLifecycleService
    {
        private readonly IUnitOfWork _uow;
        private readonly IOrderStateMachine _stateMachine;
        private readonly INotificationService _notificationService;
        private readonly IAuditService _auditService;
        private readonly TimeProvider _timeProvider;

        public OrderLifecycleService(
            IUnitOfWork uow,
            IOrderStateMachine stateMachine,
            INotificationService notificationService,
            IAuditService auditService,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _stateMachine = stateMachine;
            _notificationService = notificationService;
            _auditService = auditService;
            _timeProvider = timeProvider;
        }

        public async Task<Result> TransitionStatusAsync(
            Guid orderId,
            OrderStatus targetStatus,
            Guid actorUserId,
            string actorRole,
            string? note = null,
            string? cancelReason = null,
            string? courierName = null,
            string? trackingNumber = null,
            CancellationToken ct = default)
        {
            var hasAmbientTx = _uow.HasActiveTransaction;
            if (!hasAmbientTx)
            {
                await _uow.BeginTransactionAsync(ct);
            }

            try
            {
                var order = await _uow.Orders.Query(track: true)
                    .Include(o => o.OrderParties)
                        .ThenInclude(p => p.User)
                    .Include(o => o.OrderItems)
                        .ThenInclude(i => i.Listing)
                    .Include(o => o.OrderStatusHistories)
                    .FirstOrDefaultAsync(o => o.Id == orderId, ct);

                if (order == null)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail(ErrorCode.NotFound, "Order not found.");
                }

                var isAdmin = actorRole.Equals("Admin", StringComparison.OrdinalIgnoreCase);
                var isSystem = actorRole.Equals("System", StringComparison.OrdinalIgnoreCase);

                // IDOR Protection: Non-admins and non-system calls must be a party to the order
                if (!isAdmin && !isSystem)
                {
                    var isParty = order.OrderParties.Any(p => p.UserId == actorUserId &&
                        (order.Type == OrderType.Sale
                            ? p.Role.ToString().Equals(actorRole, StringComparison.OrdinalIgnoreCase)
                            : actorRole == "SwapParty" && (p.Role == PartyRole.Owner || p.Role == PartyRole.Proposer)));
                    if (!isParty)
                    {
                        if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                        return Result.Fail(ErrorCode.NotFound, "Order not found.");
                    }
                }

                if (isSystem && (order.Type != OrderType.Swap || order.Status != OrderStatus.AwaitingConfirmation))
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail(ErrorCode.InvalidOperation, "The swap is no longer awaiting confirmation.");
                }

                var effectiveCourier = string.IsNullOrWhiteSpace(courierName) ? order.CourierName : courierName;
                var effectiveTracking = string.IsNullOrWhiteSpace(trackingNumber) ? order.TrackingNumber : trackingNumber;

                var hasEffectiveCourierInfo = CourierCatalog.IsValid(effectiveCourier) &&
                                              !string.IsNullOrWhiteSpace(effectiveTracking);

                var validation = _stateMachine.ValidateTransition(
                    order.Type,
                    order.Status,
                    targetStatus,
                    actorRole,
                    !string.IsNullOrWhiteSpace(cancelReason ?? note),
                    hasEffectiveCourierInfo);

                if (!validation.IsSuccess)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return validation;
                }

                // Enforce mutual Swap receipt confirmation before completing or settling a Swap order
                if (order.Type == OrderType.Swap && targetStatus == OrderStatus.Completed)
                {
                    var ownerParty = order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Owner);
                    var proposerParty = order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Proposer);
                    if (ownerParty == null || proposerParty == null ||
                        !ownerParty.ReceiptConfirmed || !proposerParty.ReceiptConfirmed)
                    {
                        if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                        return Result.Fail(
                            ErrorCode.InvalidOperation,
                            "Both Owner and Proposer must confirm item receipt before completing a swap.");
                    }
                }

                var oldStatus = order.Status;
                order.Status = targetStatus;

                if (CourierCatalog.TryNormalize(courierName, out var normalizedCourier))
                {
                    order.CourierName = normalizedCourier;
                }
                else if (!string.IsNullOrWhiteSpace(courierName))
                {
                    order.CourierName = courierName.Trim();
                }

                if (!string.IsNullOrWhiteSpace(trackingNumber))
                {
                    order.TrackingNumber = trackingNumber.Trim();
                }

                var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

                // Fulfillment / Milestone timestamps & side effects
                if (targetStatus == OrderStatus.Confirmed &&
                    order.Type == OrderType.Sale &&
                    actorRole.Equals("Seller", StringComparison.OrdinalIgnoreCase))
                {
                    var sellerParty = order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Seller);
                    if (sellerParty != null)
                    {
                        sellerParty.DetailsConfirmed = true;
                    }
                }
                else if (targetStatus == OrderStatus.Shipped)
                {
                    order.ShippedAt = nowUtc;
                    foreach (var item in order.OrderItems)
                    {
                        item.ShippedAt = nowUtc;
                        item.CourierName = order.CourierName;
                        item.TrackingNumber = order.TrackingNumber;
                    }
                }
                else if (targetStatus == OrderStatus.Delivered)
                {
                    order.DeliveredAt = nowUtc;
                    foreach (var item in order.OrderItems)
                    {
                        item.DeliveredAt = nowUtc;
                    }
                }
                else if (targetStatus == OrderStatus.Completed)
                {
                    order.CompletedAt = nowUtc;

                    if (order.Type == OrderType.Sale &&
                        actorRole.Equals("Buyer", StringComparison.OrdinalIgnoreCase))
                    {
                        var buyerPartyForReceipt = order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Buyer);
                        if (buyerPartyForReceipt != null)
                        {
                            buyerPartyForReceipt.ReceiptConfirmed = true;
                        }
                    }

                    // Mark payment as paid only for non-wallet legacy COD orders
                    if (order.PaymentMethod != PaymentMethod.Wallet && order.PaymentStatus == PaymentStatus.Unpaid)
                    {
                        order.PaymentStatus = PaymentStatus.Paid;
                    }

                    // Update listings to Sold / Swapped
                    foreach (var item in order.OrderItems)
                    {
                        if (item.Listing != null)
                        {
                            item.Listing.Status = order.Type == OrderType.Sale
                                ? ListingStatus.Sold
                                : ListingStatus.Swapped;
                        }
                    }

                    // Credit seller wallet ONLY for wallet-funded sales with an actual PurchasePayment ledger entry upon reaching Completed (never COD or unpaid override)
                    if (order.Type == OrderType.Sale &&
                        order.PaymentMethod == PaymentMethod.Wallet)
                    {
                        var buyerParty = order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Buyer);
                        var buyerWallet = buyerParty != null
                            ? await _uow.Wallets.GetByUserIdAsync(buyerParty.UserId, track: false, ct)
                            : null;
                        var buyerPaymentTx = buyerWallet != null
                            ? await _uow.Wallets.GetSucceededOrderTransactionAsync(
                                buyerWallet.Id, order.Id, WalletTransactionType.PurchasePayment, ct)
                            : null;

                        var sellerParty = order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Seller);
                        var itemPrice = order.ItemPrice ?? 0m;
                        var commissionAmount = order.CommissionAmount ?? 0m;
                        var sellerProceeds = Math.Round(itemPrice - commissionAmount, 2, MidpointRounding.AwayFromZero);

                        if (buyerPaymentTx != null && sellerParty != null && sellerProceeds > 0m)
                        {
                            var sellerWallet = await EnsureWalletForUpdateAsync(sellerParty.UserId, nowUtc, ct);
                            var existingProceeds = await _uow.Wallets.GetSucceededOrderTransactionAsync(
                                sellerWallet.Id, order.Id, WalletTransactionType.SaleProceeds, ct);

                            if (existingProceeds == null)
                            {
                                sellerWallet.Balance = Math.Round(sellerWallet.Balance + sellerProceeds, 2, MidpointRounding.AwayFromZero);
                                sellerWallet.UpdatedAt = nowUtc;

                                var proceedsTx = new WalletTransaction
                                {
                                    Id = Guid.NewGuid(),
                                    WalletId = sellerWallet.Id,
                                    Type = WalletTransactionType.SaleProceeds,
                                    Status = WalletTransactionStatus.Succeeded,
                                    Amount = sellerProceeds,
                                    BalanceAfter = sellerWallet.Balance,
                                    Reference = $"WLT-ERN-{nowUtc:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}",
                                    IdempotencyKey = $"ORDER:{order.Id}:Wallet:{sellerWallet.Id}:SaleProceeds",
                                    OrderId = order.Id,
                                    Description = $"Sale proceeds for order #{order.OrderNumber}",
                                    CreatedAt = nowUtc
                                };
                                await _uow.Wallets.AddTransactionAsync(proceedsTx, ct);
                            }
                        }
                    }
                    // Credit swap price-difference recipient wallet once upon Completed (Owner or Proposer)
                    else if (order.Type == OrderType.Swap &&
                             order.PaymentMethod == PaymentMethod.Wallet)
                    {
                        var (direction, resolvedAmount) = PriceDifferenceRules.Resolve(order);
                        var recipientParty = order.OrderParties.FirstOrDefault(p => p.AmountToReceive > 0m)
                            ?? (direction == PriceDifferenceDirection.OwnerPays
                                ? order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Proposer)
                                : direction == PriceDifferenceDirection.OwnerReceives
                                    ? order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Owner)
                                    : null);
                        var priceDifference = recipientParty == null
                            ? 0m
                            : Math.Round(
                                recipientParty.AmountToReceive > 0m ? recipientParty.AmountToReceive : resolvedAmount,
                                2,
                                MidpointRounding.AwayFromZero);

                        if (recipientParty != null && priceDifference > 0m)
                        {
                            var recipientWallet = await EnsureWalletForUpdateAsync(recipientParty.UserId, nowUtc, ct);
                            var existingProceeds = await _uow.Wallets.GetSucceededOrderTransactionAsync(
                                recipientWallet.Id, order.Id, WalletTransactionType.SaleProceeds, ct);

                            if (existingProceeds == null)
                            {
                                recipientWallet.Balance = Math.Round(recipientWallet.Balance + priceDifference, 2, MidpointRounding.AwayFromZero);
                                recipientWallet.UpdatedAt = nowUtc;

                                var proceedsTx = new WalletTransaction
                                {
                                    Id = Guid.NewGuid(),
                                    WalletId = recipientWallet.Id,
                                    Type = WalletTransactionType.SaleProceeds,
                                    Status = WalletTransactionStatus.Succeeded,
                                    Amount = priceDifference,
                                    BalanceAfter = recipientWallet.Balance,
                                    Reference = $"WLT-SWP-{nowUtc:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}",
                                    IdempotencyKey = $"ORDER:{order.Id}:Wallet:{recipientWallet.Id}:SaleProceeds",
                                    OrderId = order.Id,
                                    Description = $"Swap price difference for order #{order.OrderNumber}",
                                    CreatedAt = nowUtc
                                };
                                await _uow.Wallets.AddTransactionAsync(proceedsTx, ct);
                            }
                        }
                    }
                }
                else if (targetStatus == OrderStatus.Cancelled)
                {
                    order.CancelReason = cancelReason ?? note;
                    order.CancelledByUserId = isSystem ? null : actorUserId;

                    // Refund wallet-funded sales in full (including shipping); never refund historical COD orders to wallet
                    if (order.Type == OrderType.Sale &&
                        order.PaymentMethod == PaymentMethod.Wallet &&
                        order.PaymentStatus == PaymentStatus.Paid)
                    {
                        var buyerParty = order.OrderParties.FirstOrDefault(p => p.Role == PartyRole.Buyer);
                        if (buyerParty != null)
                        {
                            var buyerWallet = await EnsureWalletForUpdateAsync(buyerParty.UserId, nowUtc, ct);
                            var existingRefund = await _uow.Wallets.GetSucceededOrderTransactionAsync(
                                buyerWallet.Id, order.Id, WalletTransactionType.Refund, ct);

                            if (existingRefund == null)
                            {
                                var originalPayment = await _uow.Wallets.GetSucceededOrderTransactionAsync(
                                    buyerWallet.Id, order.Id, WalletTransactionType.PurchasePayment, ct);
                                var refundAmount = originalPayment?.Amount
                                    ?? order.TotalAmount
                                    ?? Math.Round((order.ItemPrice ?? 0m) + (order.ShippingFee ?? 0m), 2, MidpointRounding.AwayFromZero);

                                if (refundAmount > 0m)
                                {
                                    buyerWallet.Balance = Math.Round(buyerWallet.Balance + refundAmount, 2, MidpointRounding.AwayFromZero);
                                    buyerWallet.UpdatedAt = nowUtc;

                                    var refundTx = new WalletTransaction
                                    {
                                        Id = Guid.NewGuid(),
                                        WalletId = buyerWallet.Id,
                                        Type = WalletTransactionType.Refund,
                                        Status = WalletTransactionStatus.Succeeded,
                                        Amount = refundAmount,
                                        BalanceAfter = buyerWallet.Balance,
                                        Reference = $"WLT-REF-{nowUtc:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}",
                                        IdempotencyKey = $"ORDER:{order.Id}:Wallet:{buyerWallet.Id}:Refund",
                                        OrderId = order.Id,
                                        Description = $"Full refund for cancelled order #{order.OrderNumber}",
                                        CreatedAt = nowUtc
                                    };
                                    await _uow.Wallets.AddTransactionAsync(refundTx, ct);
                                }
                            }
                        }

                        order.PaymentStatus = PaymentStatus.Refunded;
                    }
                    // Refund each participant on a wallet-funded swap who actually paid (including partial confirmation)
                    else if (order.Type == OrderType.Swap &&
                             order.PaymentMethod == PaymentMethod.Wallet)
                    {
                        bool anyRefundedOrPaid = order.PaymentStatus == PaymentStatus.Paid;

                        foreach (var party in order.OrderParties)
                        {
                            var partyWallet = await _uow.Wallets.GetByUserIdAsync(party.UserId, track: true, ct);
                            if (partyWallet == null) continue;

                            var originalPayment = await _uow.Wallets.GetSucceededOrderTransactionAsync(
                                partyWallet.Id, order.Id, WalletTransactionType.PurchasePayment, ct);
                            if (originalPayment == null || originalPayment.Amount <= 0m) continue;

                            anyRefundedOrPaid = true;

                            var existingRefund = await _uow.Wallets.GetSucceededOrderTransactionAsync(
                                partyWallet.Id, order.Id, WalletTransactionType.Refund, ct);

                            if (existingRefund == null)
                            {
                                partyWallet.Balance = Math.Round(partyWallet.Balance + originalPayment.Amount, 2, MidpointRounding.AwayFromZero);
                                partyWallet.UpdatedAt = nowUtc;

                                var refundTx = new WalletTransaction
                                {
                                    Id = Guid.NewGuid(),
                                    WalletId = partyWallet.Id,
                                    Type = WalletTransactionType.Refund,
                                    Status = WalletTransactionStatus.Succeeded,
                                    Amount = originalPayment.Amount,
                                    BalanceAfter = partyWallet.Balance,
                                    Reference = $"WLT-REF-{nowUtc:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}",
                                    IdempotencyKey = $"ORDER:{order.Id}:Wallet:{partyWallet.Id}:Refund",
                                    OrderId = order.Id,
                                    Description = $"Full refund for cancelled swap order #{order.OrderNumber}",
                                    CreatedAt = nowUtc
                                };
                                await _uow.Wallets.AddTransactionAsync(refundTx, ct);
                            }
                        }

                        if (anyRefundedOrPaid)
                        {
                            order.PaymentStatus = PaymentStatus.Refunded;
                        }
                    }
                    else if (order.PaymentMethod != PaymentMethod.CashOnDelivery && order.PaymentStatus == PaymentStatus.Paid)
                    {
                        // Historical OnlineSimulated non-wallet orders preserve status transition without wallet entry
                        order.PaymentStatus = PaymentStatus.Refunded;
                    }

                    // Release reserved listings back to Active
                    foreach (var item in order.OrderItems)
                    {
                        item.IsActive = false;
                        if (item.Listing != null && !item.Listing.IsDeleted && item.Listing.Status == ListingStatus.Reserved)
                        {
                            item.Listing.Status = ListingStatus.Active;
                        }
                    }
                }

                Guid? effectiveUserId = isSystem ? null : actorUserId;

                // Record status history entry
                var history = new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    FromStatus = oldStatus,
                    ToStatus = targetStatus,
                    Note = isSystem ? $"[System Auto-Cancelled] {cancelReason ?? note}" : (cancelReason ?? note),
                    ChangedByUserId = effectiveUserId,
                    ChangedAt = nowUtc
                };
                await _uow.Repository<OrderStatusHistory>().AddAsync(history, ct);

                // Audit log for Admin or System actions
                if (isAdmin || isSystem)
                {
                    await _auditService.LogActionAsync(new CreateAuditLogDto
                    {
                        Action = isSystem ? $"System_Order_{targetStatus}" : $"Order_{targetStatus}",
                        EntityType = "Order",
                        EntityId = order.Id.ToString(),
                        OldValue = oldStatus.ToString(),
                        NewValue = targetStatus.ToString(),
                        Reason = cancelReason ?? note,
                        AdminUserId = effectiveUserId
                    }, ct);
                }

                // Notifications
                NotifyPartiesOnStatusChange(order, targetStatus, actorUserId);

                await _uow.SaveChangesAsync(ct);
                if (!hasAmbientTx)
                {
                    await _uow.CommitAsync(ct);
                }
                return Result.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                return Result.Fail(ErrorCode.Conflict, "This order was modified by another operation. Please refresh and try again.");
            }
            catch
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                throw;
            }
        }

        private async Task<Wallet> EnsureWalletForUpdateAsync(Guid userId, DateTime nowUtc, CancellationToken ct)
        {
            var wallet = await _uow.Wallets.GetByUserIdAsync(userId, track: true, ct);
            if (wallet != null)
                return wallet;

            wallet = new Wallet
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Balance = 0m,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };
            await _uow.Wallets.AddAsync(wallet, ct);
            return wallet;
        }

        public async Task<Result> UpdatePaymentStatusAsync(
            Guid orderId,
            PaymentStatus newPaymentStatus,
            Guid adminUserId,
            string? note = null,
            CancellationToken ct = default)
        {
            var order = await _uow.Orders.Query(track: true)
                .Include(o => o.OrderStatusHistories)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            if (order.PaymentMethod == PaymentMethod.Wallet)
            {
                return Result.Fail(
                    ErrorCode.InvalidOperation,
                    "Payment status for wallet-funded orders is derived from the wallet ledger and cannot be manually overridden.");
            }

            var oldPaymentStatus = order.PaymentStatus;
            if (oldPaymentStatus == newPaymentStatus)
            {
                return Result.Ok();
            }

            order.PaymentStatus = newPaymentStatus;

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

            var history = new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                FromStatus = order.Status,
                ToStatus = order.Status,
                Note = $"Payment status updated from {oldPaymentStatus} to {newPaymentStatus}. {note}".Trim(),
                ChangedByUserId = adminUserId,
                ChangedAt = nowUtc
            };
            await _uow.Repository<OrderStatusHistory>().AddAsync(history, ct);

            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "UpdatePaymentStatus",
                EntityType = "Order",
                EntityId = order.Id.ToString(),
                OldValue = oldPaymentStatus.ToString(),
                NewValue = newPaymentStatus.ToString(),
                Reason = note,
                AdminUserId = adminUserId
            }, ct);

            var hasAmbientTx = _uow.HasActiveTransaction;
            if (!hasAmbientTx)
            {
                await _uow.BeginTransactionAsync(ct);
            }

            try
            {
                await _uow.SaveChangesAsync(ct);
                if (!hasAmbientTx)
                {
                    await _uow.CommitAsync(ct);
                }
                return Result.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                return Result.Fail(ErrorCode.Conflict, "This order was modified by another operation. Please refresh and try again.");
            }
            catch
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                throw;
            }
        }

        public async Task<Result> UpdateCourierInfoAsync(
            Guid orderId,
            string courierName,
            string trackingNumber,
            Guid adminUserId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(courierName))
            {
                return Result.Fail(ErrorCode.ValidationError, "Courier name is required.");
            }

            if (string.IsNullOrWhiteSpace(trackingNumber))
            {
                return Result.Fail(ErrorCode.ValidationError, "Tracking number is required.");
            }

            var order = await _uow.Orders.Query(track: true)
                .Include(o => o.OrderItems)
                .Include(o => o.OrderStatusHistories)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            if (order.PaymentMethod == PaymentMethod.Wallet)
            {
                return Result.Fail(
                    ErrorCode.InvalidOperation,
                    "Payment status for wallet-funded orders is derived from the wallet ledger and cannot be manually overridden.");
            }

            var oldCourier = order.CourierName;
            var oldTracking = order.TrackingNumber;

            order.CourierName = courierName.Trim();
            order.TrackingNumber = trackingNumber.Trim();

            foreach (var item in order.OrderItems)
            {
                item.CourierName = order.CourierName;
                item.TrackingNumber = order.TrackingNumber;
            }

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

            var history = new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                FromStatus = order.Status,
                ToStatus = order.Status,
                Note = $"Logistics assigned: Courier '{courierName.Trim()}', Tracking #{trackingNumber.Trim()}",
                ChangedByUserId = adminUserId,
                ChangedAt = nowUtc
            };
            await _uow.Repository<OrderStatusHistory>().AddAsync(history, ct);

            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "UpdateCourierInfo",
                EntityType = "Order",
                EntityId = order.Id.ToString(),
                OldValue = $"{oldCourier} / {oldTracking}",
                NewValue = $"{order.CourierName} / {order.TrackingNumber}",
                Reason = "Assigned logistics details",
                AdminUserId = adminUserId
            }, ct);

            var hasAmbientTx = _uow.HasActiveTransaction;
            if (!hasAmbientTx)
            {
                await _uow.BeginTransactionAsync(ct);
            }

            try
            {
                await _uow.SaveChangesAsync(ct);
                if (!hasAmbientTx)
                {
                    await _uow.CommitAsync(ct);
                }
                return Result.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                return Result.Fail(ErrorCode.Conflict, "This order was modified by another operation. Please refresh and try again.");
            }
            catch
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                throw;
            }
        }

        public async Task<Result> AddInternalNoteAsync(
            Guid orderId,
            string note,
            Guid adminUserId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(note) || note.Trim().Length > 500)
            {
                return Result.Fail(ErrorCode.ValidationError, "Enter a note of up to 500 characters.");
            }

            var order = await _uow.Orders.Query(track: true)
                .Include(o => o.OrderStatusHistories)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            if (order.PaymentMethod == PaymentMethod.Wallet)
            {
                return Result.Fail(
                    ErrorCode.InvalidOperation,
                    "Payment status for wallet-funded orders is derived from the wallet ledger and cannot be manually overridden.");
            }

            order.InternalNote = note.Trim();

            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "AddInternalNote",
                EntityType = "Order",
                EntityId = order.Id.ToString(),
                NewValue = note.Trim(),
                Reason = "Internal admin note",
                AdminUserId = adminUserId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }

        private void NotifyPartiesOnStatusChange(Order order, OrderStatus targetStatus, Guid actorUserId)
        {
            var otherParties = order.OrderParties.Where(p => p.UserId != actorUserId).ToList();
            if (!otherParties.Any()) return;

            NotificationType? nType = targetStatus switch
            {
                OrderStatus.Confirmed => NotificationType.OrderConfirmed,
                OrderStatus.Shipped => NotificationType.OrderShipped,
                OrderStatus.Delivered => NotificationType.OrderDelivered,
                OrderStatus.Completed => NotificationType.OrderCompleted,
                OrderStatus.Cancelled => NotificationType.OrderCancelled,
                _ => null
            };

            if (!nType.HasValue) return;

            var title = $"Order #{order.OrderNumber} {targetStatus}";
            var message = $"Your order #{order.OrderNumber} status has changed to {targetStatus}.";
            var linkType = order.Type == OrderType.Swap ? "SwapOrder" : "Order";

            foreach (var party in otherParties)
            {
                var roleLinkType = party.Role == PartyRole.Seller ? "Sale" : linkType;
                var url = NotificationLinks.ResolveUrl(nType.Value, roleLinkType, order.Id);

                _notificationService.Create(
                    party.UserId,
                    nType.Value,
                    title,
                    message,
                    url,
                    order.Id,
                    roleLinkType);
            }
        }
    }
}
