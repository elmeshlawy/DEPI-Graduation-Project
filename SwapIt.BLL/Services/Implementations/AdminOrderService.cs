using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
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
    public class AdminOrderService : IAdminOrderService
    {
        private readonly IUnitOfWork _uow;
        private readonly IOrderLifecycleService _lifecycleService;
        private readonly IOrderStateMachine _stateMachine;
        private readonly IAuditService _auditService;
        private readonly IIdentityBridge _identityBridge;
        private readonly TimeProvider _timeProvider;

        public AdminOrderService(
            IUnitOfWork uow,
            IOrderLifecycleService lifecycleService,
            IOrderStateMachine stateMachine,
            IAuditService auditService,
            IIdentityBridge identityBridge,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _lifecycleService = lifecycleService;
            _stateMachine = stateMachine;
            _auditService = auditService;
            _identityBridge = identityBridge;
            _timeProvider = timeProvider;
        }

        public async Task<Result<PagedResult<AdminOrderListItemDto>>> GetOrdersAsync(Guid adminId, AdminOrderFilterDto filter, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<PagedResult<AdminOrderListItemDto>>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var page = Math.Max(1, filter.Page);
            var pageSize = Math.Clamp(filter.PageSize <= 0 ? 15 : filter.PageSize, 1, 100);

            var (items, totalCount) = await _uow.Orders.GetOrdersAdminPagedAsync(
                search: filter.Search,
                type: filter.Type,
                status: filter.Status,
                paymentStatus: filter.PaymentStatus,
                fromDate: filter.FromDate,
                toDate: filter.ToDate,
                page: page,
                pageSize: pageSize,
                ct: ct);

            var walletOrderIds = items
                .Where(o => o.PaymentMethod == PaymentMethod.Wallet)
                .Select(o => o.Id)
                .ToList();
            var walletTxs = walletOrderIds.Count > 0
                ? await _uow.Wallets.GetSucceededTransactionsByOrderIdsAsync(walletOrderIds, ct)
                : Array.Empty<WalletTransaction>();

            var dtos = items.Select(o =>
            {
                var parties = o.OrderParties.Select(p => p.User?.FullName ?? p.Role.ToString()).ToList();
                var summary = string.Join(" & ", parties);
                var derivedPayment = WalletPaymentStatusResolver.Derive(o, walletTxs);

                return new AdminOrderListItemDto
                {
                    OrderId = o.Id,
                    OrderNumber = o.OrderNumber,
                    Type = o.Type,
                    Status = o.Status,
                    PaymentMethod = o.PaymentMethod,
                    PaymentStatus = derivedPayment.Status,
                    TotalAmount = RevenueCalculator.CalculateOrderTotal(o),
                    PlatformFees = RevenueCalculator.CalculatePlatformRevenue(o),
                    PartiesSummary = summary,
                    CreatedAt = o.CreatedAt,
                    CompletedAt = o.CompletedAt
                };
            }).ToList();

            var paged = new PagedResult<AdminOrderListItemDto>(dtos, totalCount, page, pageSize);
            return Result.Ok(paged);
        }

        public async Task<Result<AdminOrderDetailsDto>> GetOrderDetailsAsync(Guid adminId, Guid orderId, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<AdminOrderDetailsDto>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var order = await _uow.Orders.GetOrderDetailsAdminAsync(orderId, ct);
            if (order == null)
            {
                return Result.Fail<AdminOrderDetailsDto>(ErrorCode.NotFound, "Order not found.");
            }

            var allowedNextStatuses = _stateMachine.GetAllowedNext(order.Type, order.Status, "Admin").ToList();
            var orderWalletTxs = order.PaymentMethod == PaymentMethod.Wallet
                ? await _uow.Wallets.GetSucceededTransactionsByOrderIdsAsync(new[] { order.Id }, ct)
                : Array.Empty<WalletTransaction>();
            var derivedPayment = WalletPaymentStatusResolver.Derive(order, orderWalletTxs);

            var partyDtos = order.OrderParties.Select(p => new AdminOrderPartyDetailsDto
            {
                PartyId = p.Id,
                Role = p.Role,
                UserId = p.UserId,
                FullName = p.User?.FullName ?? "Unknown",
                Email = p.User?.Email ?? string.Empty,
                PhoneNumber = p.PhoneNumber ?? p.User?.PhoneNumber ?? string.Empty,
                AddressLabel = p.AddressLabel,
                Street = p.Street,
                City = p.City,
                Governorate = p.Governorate,
                PlatformFee = p.PlatformFee,
                ShippingFee = p.ShippingFee,
                AmountToPay = p.AmountToPay,
                AmountToReceive = p.AmountToReceive,
                DetailsConfirmed = p.DetailsConfirmed,
                ReceiptConfirmed = p.ReceiptConfirmed
            }).ToList();

            var itemDtos = order.OrderItems.Select(i =>
            {
                var cover = i.Listing?.ListingImages?.OrderBy(img => img.SortOrder).Select(img => img.ImagePath).FirstOrDefault();

                return new AdminOrderItemDetailsDto
                {
                    ItemId = i.Id,
                    ListingId = i.ListingId,
                    TitleSnapshot = i.TitleSnapshot,
                    PriceSnapshot = i.PriceSnapshot,
                    ImagePath = cover,
                    CourierName = i.CourierName ?? order.CourierName,
                    TrackingNumber = i.TrackingNumber ?? order.TrackingNumber,
                    ShippedAt = i.ShippedAt ?? order.ShippedAt,
                    DeliveredAt = i.DeliveredAt ?? order.DeliveredAt,
                    FromUserName = i.FromUser?.FullName ?? "Sender",
                    ToUserName = i.ToUser?.FullName ?? "Recipient"
                };
            }).ToList();

            var histories = order.OrderStatusHistories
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

            var notes = order.OrderNotes
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new AdminOrderNoteDto
                {
                    Id = n.Id,
                    OrderId = n.OrderId,
                    AdminId = n.AdminId,
                    AdminName = n.Admin?.FullName ?? "Admin",
                    Text = n.Text,
                    CreatedAt = n.CreatedAt
                }).ToList();

            var details = new AdminOrderDetailsDto
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                Type = order.Type,
                Status = order.Status,
                PaymentMethod = order.PaymentMethod,
                PaymentStatus = derivedPayment.Status,
                IsWalletManagedPayment = derivedPayment.IsWalletManaged,
                PaymentLedgerSummary = derivedPayment.LedgerSummary,
                CommissionPercent = order.CommissionPercent,
                CancelReason = order.CancelReason,
                CancelledByName = order.CancelledByUser?.FullName,
                CreatedAt = order.CreatedAt,
                CompletedAt = order.CompletedAt,

                Parties = partyDtos,
                Items = itemDtos,
                StatusHistories = histories,
                Notes = notes,
                AvailableNextStatuses = allowedNextStatuses,

                CourierName = order.CourierName,
                TrackingNumber = order.TrackingNumber,
                InternalNote = order.InternalNote,
                ProblemNote = order.ProblemNote
            };

            return Result.Ok(details);
        }

        public async Task<Result> UpdateStatusAsync(
            Guid adminId,
            Guid orderId,
            OrderStatus targetStatus,
            string? note = null,
            string? courierName = null,
            string? trackingNumber = null,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            if (targetStatus == OrderStatus.Completed)
            {
                return Result.Fail(
                    ErrorCode.Unauthorized,
                    "Orders cannot be manually marked as Completed by an administrator. Completion occurs automatically when participants confirm receipt.");
            }

            if (targetStatus == OrderStatus.Confirmed)
            {
                return Result.Fail(
                    ErrorCode.Unauthorized,
                    "Only the seller or both swap participants can confirm an order.");
            }

            if (targetStatus == OrderStatus.Shipped)
            {
                var existing = await _uow.Orders.GetByIdAsync(orderId, ct);
                if (existing == null)
                {
                    return Result.Fail(ErrorCode.NotFound, "Order not found.");
                }

                var effectiveCourier = string.IsNullOrWhiteSpace(courierName) ? existing.CourierName : courierName;
                var effectiveTracking = string.IsNullOrWhiteSpace(trackingNumber) ? existing.TrackingNumber : trackingNumber;

                if (!CourierCatalog.TryNormalize(effectiveCourier, out var normalizedCourier))
                {
                    return Result.Fail(ErrorCode.ValidationError, "Please select an approved courier (Bosta, Aramex, or Mylerz) before marking the order as Shipped.");
                }

                if (string.IsNullOrWhiteSpace(effectiveTracking) || effectiveTracking.Trim().Length < 2 || effectiveTracking.Trim().Length > 100)
                {
                    return Result.Fail(ErrorCode.ValidationError, "Tracking number is required (2 to 100 characters) before marking the order as Shipped.");
                }

                courierName = normalizedCourier;
                trackingNumber = effectiveTracking.Trim();
            }

            return await _lifecycleService.TransitionStatusAsync(
                orderId: orderId,
                targetStatus: targetStatus,
                actorUserId: adminId,
                actorRole: "Admin",
                note: note,
                courierName: courierName,
                trackingNumber: trackingNumber,
                ct: ct);
        }

        public async Task<Result> DispatchOrderAsync(
            Guid adminId,
            Guid orderId,
            string courierName,
            string trackingNumber,
            string? note = null,
            CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            if (!CourierCatalog.TryNormalize(courierName, out var normalizedCourier))
            {
                return Result.Fail(ErrorCode.ValidationError, "Please select an approved courier (Bosta, Aramex, or Mylerz).");
            }

            if (string.IsNullOrWhiteSpace(trackingNumber) || trackingNumber.Trim().Length < 2 || trackingNumber.Trim().Length > 100)
            {
                return Result.Fail(ErrorCode.ValidationError, "Please enter a valid tracking number (2 to 100 characters).");
            }

            var normalizedTracking = trackingNumber.Trim();
            var dispatchNote = string.IsNullOrWhiteSpace(note)
                ? $"Dispatched via {normalizedCourier} (Tracking #{normalizedTracking})."
                : note.Trim();

            return await _lifecycleService.TransitionStatusAsync(
                orderId: orderId,
                targetStatus: OrderStatus.Shipped,
                actorUserId: adminId,
                actorRole: "Admin",
                note: dispatchNote,
                courierName: normalizedCourier,
                trackingNumber: normalizedTracking,
                ct: ct);
        }

        public async Task<Result> CancelOrderAsync(Guid adminId, Guid orderId, string? reason, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var order = await _uow.Orders.GetByIdAsync(orderId, ct);
            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            if (order.Status == OrderStatus.Completed || order.Status == OrderStatus.Cancelled)
            {
                return Result.Fail(ErrorCode.InvalidOperation, $"Cannot cancel an order that is already {order.Status}.");
            }

            // BR-13: Mandatory cancellation reason when Shipped or Delivered
            if ((order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Delivered) && string.IsNullOrWhiteSpace(reason))
            {
                return Result.Fail(ErrorCode.ValidationError, "A detailed cancellation reason is required for orders that have already been shipped or delivered.");
            }

            return await _lifecycleService.TransitionStatusAsync(
                orderId: orderId,
                targetStatus: OrderStatus.Cancelled,
                actorUserId: adminId,
                actorRole: "Admin",
                cancelReason: reason?.Trim(),
                ct: ct);
        }

        public async Task<Result> UpdatePaymentStatusAsync(Guid adminId, Guid orderId, PaymentStatus newStatus, string? note = null, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var order = await _uow.Orders.GetByIdAsync(orderId, ct);
            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            if (order.PaymentMethod == PaymentMethod.Wallet)
            {
                return Result.Fail(
                    ErrorCode.InvalidOperation,
                    "Payment status for wallet-funded orders is derived automatically from the wallet ledger and cannot be manually overridden.");
            }

            var validation = PaymentStatusRules.ValidateTransition(order.PaymentStatus, newStatus, order.Status);
            if (!validation.IsSuccess)
            {
                return validation;
            }

            return await _lifecycleService.UpdatePaymentStatusAsync(orderId, newStatus, adminId, note, ct);
        }

        public async Task<Result> UpdateCourierInfoAsync(Guid adminId, Guid orderId, string courierName, string trackingNumber, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var order = await _uow.Orders.GetByIdAsync(orderId, ct);
            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            if (order.Status != OrderStatus.Confirmed && order.Status != OrderStatus.Shipped)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "Courier details can only be assigned or updated while an order is Confirmed or Shipped.");
            }

            if (!CourierCatalog.TryNormalize(courierName, out var normalizedCourier))
            {
                return Result.Fail(ErrorCode.ValidationError, "Please select an approved courier (Bosta, Aramex, or Mylerz).");
            }

            if (string.IsNullOrWhiteSpace(trackingNumber) || trackingNumber.Trim().Length < 2 || trackingNumber.Trim().Length > 100)
            {
                return Result.Fail(ErrorCode.ValidationError, "Tracking number must be between 2 and 100 characters.");
            }

            return await _lifecycleService.UpdateCourierInfoAsync(orderId, normalizedCourier, trackingNumber.Trim(), adminId, ct);
        }

        public async Task<Result> AddInternalNoteAsync(Guid adminId, Guid orderId, string text, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > 500)
            {
                return Result.Fail(ErrorCode.ValidationError, "Internal note cannot be empty and must not exceed 500 characters.");
            }

            var order = await _uow.Orders.Query(track: true)
                .Include(o => o.OrderStatusHistories)
                .Include(o => o.OrderNotes)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

            var noteEntity = new OrderNote
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                AdminId = adminId,
                Text = text.Trim(),
                CreatedAt = nowUtc
            };
            await _uow.OrderNotes.AddAsync(noteEntity, ct);

            order.InternalNote = text.Trim();


            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "AddInternalNote",
                EntityType = "Order",
                EntityId = order.Id.ToString(),
                NewValue = text.Trim(),
                Reason = "Admin internal note added",
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result<ExportCsvResultDto>> ExportOrdersCsvAsync(Guid adminId, AdminOrderFilterDto filter, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<ExportCsvResultDto>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            // Cap at 10,000 rows
            var (items, _) = await _uow.Orders.GetOrdersAdminPagedAsync(
                search: filter.Search,
                type: filter.Type,
                status: filter.Status,
                paymentStatus: filter.PaymentStatus,
                fromDate: filter.FromDate,
                toDate: filter.ToDate,
                page: 1,
                pageSize: 10000,
                ct: ct);

            var headers = new[]
            {
                "Order Number",
                "Type",
                "Status",
                "Payment Method",
                "Payment Status",
                "Total Amount",
                "Platform Revenue",
                "Created At",
                "Completed At",
                "Parties Summary"
            };

            var rows = items.Select(o =>
            {
                var parties = o.OrderParties.Select(p => p.User?.FullName ?? p.Role.ToString());
                var summary = string.Join(" & ", parties);
                var revenue = RevenueCalculator.CalculatePlatformRevenue(o);
                var total = RevenueCalculator.CalculateOrderTotal(o);

                return new[]
                {
                    o.OrderNumber,
                    o.Type.ToString(),
                    o.Status.ToString(),
                    o.PaymentMethod.ToString(),
                    o.PaymentStatus.ToString(),
                    total.ToString("F2"),
                    revenue.ToString("F2"),
                    o.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                    o.CompletedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty,
                    summary
                };
            });

            var csvBytes = CsvWriter.WriteCsv(headers, rows);
            var timestamp = _timeProvider.GetUtcNow().ToString("yyyyMMddHHmmss");

            var result = new ExportCsvResultDto
            {
                FileName = $"orders-export-{timestamp}.csv",
                FileBytes = csvBytes,
                ContentType = "text/csv"
            };

            return Result.Ok(result);
        }
    }
}
