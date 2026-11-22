using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Category;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface ICategoryService
    {
        Task<Result<IReadOnlyList<CategoryDto>>> GetActiveCategoriesAsync(CancellationToken ct = default);
        Task<Result<IReadOnlyList<CategoryOptionDto>>> GetCategoryOptionsAsync(CancellationToken ct = default);
    }
}
