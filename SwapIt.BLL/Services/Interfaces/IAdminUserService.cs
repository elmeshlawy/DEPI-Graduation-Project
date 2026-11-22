using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IAdminUserService
    {
        Task<Result<PagedResult<AdminUserListItemDto>>> GetUsersAsync(Guid adminId, AdminUsersFilterDto filter, CancellationToken ct = default);
        Task<Result> BlockUserAsync(Guid adminId, BlockUserDto dto, CancellationToken ct = default);
        Task<Result> UnblockUserAsync(Guid adminId, Guid userId, CancellationToken ct = default);
    }
}
