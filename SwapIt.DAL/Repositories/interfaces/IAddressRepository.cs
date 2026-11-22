using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface IAddressRepository : IGenericRepository<Address>
    {
        // IDOR protected
        Task<IReadOnlyList<Address>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
        Task<Address?> GetByIdAndUserAsync(Guid addressId, Guid userId, bool track = false, CancellationToken ct = default);
        Task<Address?> GetDefaultAddressAsync(Guid userId, CancellationToken ct = default);
        Task SetDefaultAddressAsync(Guid addressId, Guid userId, CancellationToken ct = default);
    }
}
