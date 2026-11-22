using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IAdminDashboardService
    {
        Task<Result<AdminDashboardDto>> GetDashboardAsync(Guid adminId, CancellationToken ct = default);
    }
}
