using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for managing user delivery addresses (BR-17).
    /// All methods require userId to guarantee Insecure Direct Object Reference (IDOR) protection.
    /// </summary>
    public interface IAddressRepository : IGenericRepository<Address>
    {
        /// <summary>Retrieves all addresses belonging to the specified user, default address first (IDOR protected).</summary>
        Task<IReadOnlyList<Address>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
        /// <summary>Retrieves a specific address only if owned by the given user; prevents IDOR access (returns null if unowned).</summary>
        Task<Address?> GetByIdAndUserAsync(Guid addressId, Guid userId, bool track = false, CancellationToken ct = default);
        /// <summary>Retrieves the user's primary/default delivery address for fast checkout pre-fill.</summary>
        Task<Address?> GetDefaultAddressAsync(Guid userId, CancellationToken ct = default);
        /// <summary>Sets an address as default while clearing default flags on all other addresses owned by the user.</summary>
        Task SetDefaultAddressAsync(Guid addressId, Guid userId, CancellationToken ct = default);
    }
}
