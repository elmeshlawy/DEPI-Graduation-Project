using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    /// <summary>
    /// Settings repository implementation managing the singleton system FeeSettings (BR-08).
    /// Always addresses record Id = 1 and provides hardcoded fallback defaults if unseeded.
    /// </summary>
    public class SettingsRepository : GenericRepository<FeeSettings>, ISettingsRepository
    {
        public SettingsRepository(AppDbContext context) : base(context) { }

        public async Task<FeeSettings> GetFeeSettingsAsync(CancellationToken ct = default)
        {
            var settings = await _set.AsNoTracking()
                                     .Include(s => s.UpdatedByUser)
                                     .FirstOrDefaultAsync(s => s.Id == 1, ct);

            if (settings == null)
            {
                // Fallback default fees (30 EGP swap fee, 5% commission, 50 EGP shipping)
                return new FeeSettings
                {
                    Id = 1,
                    SwapFeePerParty = 30m,
                    SaleCommissionPercent = 5m,
                    ShippingFee = 50m,
                    UpdatedAt = DateTime.UtcNow
                };
            }

            return settings;
        }

        public async Task UpdateFeeSettingsAsync(FeeSettings settings, CancellationToken ct = default)
        {
            var existing = await _set.FirstOrDefaultAsync(s => s.Id == 1, ct);
            if (existing == null)
            {
                settings.Id = 1;
                settings.UpdatedAt = DateTime.UtcNow;
                await _set.AddAsync(settings, ct);
            }
            else
            {
                existing.SwapFeePerParty = settings.SwapFeePerParty;
                existing.SaleCommissionPercent = settings.SaleCommissionPercent;
                existing.ShippingFee = settings.ShippingFee;
                existing.UpdatedByUserID = settings.UpdatedByUserID;
                existing.UpdatedAt = DateTime.UtcNow;
                _set.Update(existing);
            }
        }
    }
}
