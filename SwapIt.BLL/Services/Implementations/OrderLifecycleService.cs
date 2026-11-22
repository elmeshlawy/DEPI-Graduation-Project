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
            var order = await _uow.Orders.Query()
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Listing)
                .Include(o => o.OrderStatusHistories)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            var isAdmin = actorRole.Equals("Admin", StringComparison.OrdinalIgnoreCase);
            var isSystem = actorRole.Equals("System", StringComparison.OrdinalIgnoreCase);

            // IDOR Protection: Non-admins and non-system calls must be a party to the order
            if (!isAdmin && !isSystem)
            {
                var isParty = order.OrderParties.Any(p => p.UserId == actorUserId);
                if (!isParty)
                {
                    return Result.Fail(ErrorCode.NotFound, "Order not found.");
                }
            }

            var hasEffectiveCourierInfo = !string.IsNullOrWhiteSpace(courierName ?? order.CourierName) &&
                                          !string.IsNullOrWhiteSpace(trackingNumber ?? order.TrackingNumber);

            var validation = _stateMachine.ValidateTransition(
                order.Type,
                order.Status,
                targetStatus,
                actorRole,
                !string.IsNullOrWhiteSpace(cancelReason ?? note),
                hasEffectiveCourierInfo);

            if (!validation.IsSuccess)
            {
                return validation;
            }

            var oldStatus = order.Status;
            order.Status = targetStatus;

            if (!string.IsNullOrWhiteSpace(courierName))
            {
                order.CourierName = courierName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(trackingNumber))
            {
                order.TrackingNumber = trackingNumber.Trim();
            }

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

            // Fulfillment / Milestone timestamps & side effects
            if (targetStatus == OrderStatus.Shipped)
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

                // Mark payment as paid if cash on delivery
                if (order.PaymentStatus == PaymentStatus.Unpaid)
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
            }
            else if (targetStatus == OrderStatus.Cancelled)
            {
                order.CancelReason = cancelReason ?? note;
                order.CancelledByUserId = actorUserId;

                // Refund payment if was paid
                if (order.PaymentStatus == PaymentStatus.Paid)
                {
                    order.PaymentStatus = PaymentStatus.Refunded;
                }

                // Release reserved listings back to Active
                foreach (var item in order.OrderItems)
                {
                    if (item.Listing != null && !item.Listing.IsDeleted && item.Listing.Status == ListingStatus.Reserved)
                    {
                        item.Listing.Status = ListingStatus.Active;
                    }
                }
            }

            // Determine effective user for status history (satisfying foreign key constraint to AspNetUsers)
            var effectiveUserId = (isSystem && actorUserId == Guid.Empty)
                ? (order.OrderParties.FirstOrDefault()?.UserId ?? Guid.Empty)
                : actorUserId;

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
            order.OrderStatusHistories.Add(history);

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

            // Save with ambient transaction support and concurrency catch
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

        public async Task<Result> UpdatePaymentStatusAsync(
            Guid orderId,
            PaymentStatus newPaymentStatus,
            Guid adminUserId,
            string? note = null,
            CancellationToken ct = default)
        {
            var order = await _uow.Orders.Query()
                .Include(o => o.OrderStatusHistories)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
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
            order.OrderStatusHistories.Add(history);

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

            var order = await _uow.Orders.Query()
                .Include(o => o.OrderItems)
                .Include(o => o.OrderStatusHistories)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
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
            order.OrderStatusHistories.Add(history);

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
            if (string.IsNullOrWhiteSpace(note))
            {
                return Result.Fail(ErrorCode.ValidationError, "Note content cannot be empty.");
            }

            var order = await _uow.Orders.Query()
                .Include(o => o.OrderStatusHistories)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            order.InternalNote = note.Trim();

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

            var history = new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                FromStatus = order.Status,
                ToStatus = order.Status,
                Note = $"[Admin Note] {note.Trim()}",
                ChangedByUserId = adminUserId,
                ChangedAt = nowUtc
            };
            order.OrderStatusHistories.Add(history);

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
