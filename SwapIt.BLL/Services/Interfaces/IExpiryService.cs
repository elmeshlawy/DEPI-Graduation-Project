using SwapIt.BLL.DTOs;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IExpiryService
    {
        Task<ExpiryRunResult> ProcessExpirationsAsync(
            int proposalExpiryDays = 7,
            int swapConfirmationHours = 48,
            CancellationToken ct = default);
    }
}
