using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IAdminSettingsService
    {
        Task<Result<AdminFeeSettingsDto>> GetFeeSettingsAsync(Guid adminId, CancellationToken ct = default);
        Task<Result> UpdateFeeSettingsAsync(Guid adminId, UpdateFeeSettingsDto dto, CancellationToken ct = default);
    }
}
