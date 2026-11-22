using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IAdminCategoryService
    {
        Task<Result<IReadOnlyList<AdminCategoryListItemDto>>> GetAllAsync(Guid adminId, CancellationToken ct = default);
        Task<Result<AdminCategoryListItemDto>> GetByIdAsync(Guid adminId, Guid id, CancellationToken ct = default);
        Task<Result<Guid>> CreateAsync(Guid adminId, CreateCategoryDto dto, CancellationToken ct = default);
        Task<Result> UpdateAsync(Guid adminId, UpdateCategoryDto dto, CancellationToken ct = default);
        Task<Result<bool>> ToggleActiveAsync(Guid adminId, Guid id, CancellationToken ct = default);
        Task<Result> DeleteAsync(Guid adminId, Guid id, CancellationToken ct = default);
    }
}
