using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class AdminSettingsService : IAdminSettingsService
    {
        private readonly IUnitOfWork _uow;
        private readonly IAuditService _auditService;
        private readonly IIdentityBridge _identityBridge;
        private readonly TimeProvider _timeProvider;

        public AdminSettingsService(
            IUnitOfWork uow,
            IAuditService auditService,
            IIdentityBridge identityBridge,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _auditService = auditService;
            _identityBridge = identityBridge;
            _timeProvider = timeProvider;
        }

        public async Task<Result<AdminFeeSettingsDto>> GetFeeSettingsAsync(Guid adminId, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<AdminFeeSettingsDto>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var settings = await _uow.Settings.Query()
                .Include(s => s.UpdatedByUser)
                .FirstOrDefaultAsync(s => s.Id == 1, ct);

            if (settings == null)
            {
                settings = await _uow.Settings.GetFeeSettingsAsync(ct);
            }

            var dto = new AdminFeeSettingsDto
            {
                Id = settings.Id,
                SwapFeePerParty = settings.SwapFeePerParty,
                SaleCommissionPercent = settings.SaleCommissionPercent,
                ShippingFee = settings.ShippingFee,
                UpdatedAt = settings.UpdatedAt,
                UpdatedByAdminName = settings.UpdatedByUser?.FullName ?? "System Initializer"
            };

            return Result.Ok(dto);
        }

        public async Task<Result> UpdateFeeSettingsAsync(Guid adminId, UpdateFeeSettingsDto dto, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var validation = FeeSettingsValidator.Validate(dto.SwapFeePerParty, dto.SaleCommissionPercent, dto.ShippingFee);
            if (!validation.IsSuccess)
            {
                return validation;
            }

            var settings = await _uow.Settings.GetFeeSettingsAsync(ct);

            var oldValue = $"SwapFee: {settings.SwapFeePerParty}, Commission: {settings.SaleCommissionPercent}%, Shipping: {settings.ShippingFee}";
            var newValue = $"SwapFee: {dto.SwapFeePerParty}, Commission: {dto.SaleCommissionPercent}%, Shipping: {dto.ShippingFee}";

            // NOTE (BR-08): Modifying platform fee settings applies strictly to NEW listings and orders.
            // Existing orders, order items, and swap proposals preserve immutable financial snapshots
            // (ItemPrice, CommissionPercent, CommissionAmount, ShippingFee, TotalAmount, CashTopUp)
            // captured at creation. No historical orders are modified or recalculated.
            settings.SwapFeePerParty = dto.SwapFeePerParty;
            settings.SaleCommissionPercent = dto.SaleCommissionPercent;
            settings.ShippingFee = dto.ShippingFee;
            settings.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;
            settings.UpdatedByUserID = adminId;

            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "UpdateFeeSettings",
                EntityType = "FeeSettings",
                EntityId = settings.Id.ToString(),
                OldValue = oldValue,
                NewValue = newValue,
                Reason = "Admin updated platform fee configuration",
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }
    }
}
