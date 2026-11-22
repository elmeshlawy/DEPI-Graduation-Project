using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface ICategoryRepository : IGenericRepository<Category>
    {
        Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken ct = default);
        Task<IReadOnlyList<(Category Category, int ListingCount)>> GetCategoriesWithListingCountAsync(CancellationToken ct = default);
        Task<int> GetListingCountAsync(Guid categoryId, CancellationToken ct = default);
        Task<bool> HasListingsAsync(Guid categoryId, CancellationToken ct = default);
        Task<bool> IsNameUniqueAsync(string name, Guid? excludeId = null, CancellationToken ct = default);
    }
}
