using SwapIt.BLL.DTOs.Admin;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IAuditService
    {
        Task LogActionAsync(CreateAuditLogDto dto, CancellationToken ct = default);
    }
}
