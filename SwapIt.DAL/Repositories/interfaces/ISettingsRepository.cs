using SwapIt.DAL.Models;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for the singleton system FeeSettings (BR-08).
    /// Used by FeeCalculator during order creation and by administrators in the settings panel.
    /// </summary>
    public interface ISettingsRepository : IGenericRepository<FeeSettings>
    {
        /// <summary>Retrieves the singleton FeeSettings row (Id = 1), creating standard defaults if missing.</summary>
        Task<FeeSettings> GetFeeSettingsAsync(CancellationToken ct = default);
        /// <summary>Updates the singleton FeeSettings row and records the modification timestamp and admin actor.</summary>
        Task UpdateFeeSettingsAsync(FeeSettings settings, CancellationToken ct = default);
    }
}
