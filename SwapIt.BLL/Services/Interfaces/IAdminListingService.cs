using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IAdminListingService
    {
        Task<Result<PagedResult<AdminListingListItemDto>>> GetListingsAsync(Guid adminId, AdminListingFilterDto filter, CancellationToken ct = default);
        Task<Result> DeactivateListingAsync(Guid adminId, AdminListingActionDto dto, CancellationToken ct = default);
        Task<Result> ReactivateListingAsync(Guid adminId, AdminListingActionDto dto, CancellationToken ct = default);
        Task<Result> RemoveListingAsync(Guid adminId, AdminListingActionDto dto, CancellationToken ct = default);
    }
}
