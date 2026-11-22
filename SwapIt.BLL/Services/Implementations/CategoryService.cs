using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Category;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;

        public CategoryService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<IReadOnlyList<CategoryDto>>> GetActiveCategoriesAsync(CancellationToken ct = default)
        {
            var categoriesWithCount = await _unitOfWork.Categories.GetCategoriesWithListingCountAsync(ct);
            var dtos = categoriesWithCount
                .Where(c => c.Category.IsActive)
                .Select(c => new CategoryDto
                {
                    Id = c.Category.Id,
                    Name = c.Category.Name,
                    IsActive = c.Category.IsActive,
                    ListingCount = c.ListingCount
                })
                .ToList();

            return Result<IReadOnlyList<CategoryDto>>.Ok(dtos);
        }

        public async Task<Result<IReadOnlyList<CategoryOptionDto>>> GetCategoryOptionsAsync(CancellationToken ct = default)
        {
            var active = await _unitOfWork.Categories.GetActiveCategoriesAsync(ct);
            var options = active
                .OrderBy(c => c.Name)
                .Select(c => new CategoryOptionDto
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToList();

            return Result<IReadOnlyList<CategoryOptionDto>>.Ok(options);
        }
    }
}
