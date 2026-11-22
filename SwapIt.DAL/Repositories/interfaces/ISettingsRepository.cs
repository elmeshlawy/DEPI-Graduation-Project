using SwapIt.DAL.Models;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface ISettingsRepository : IGenericRepository<FeeSettings>
    {
        Task<FeeSettings> GetFeeSettingsAsync(CancellationToken ct = default);
        Task UpdateFeeSettingsAsync(FeeSettings settings, CancellationToken ct = default);
    }
}
