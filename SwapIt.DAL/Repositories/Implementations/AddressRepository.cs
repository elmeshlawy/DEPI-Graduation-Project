using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    public class AddressRepository : GenericRepository<Address>, IAddressRepository
    {
        public AddressRepository(AppDbContext context) : base(context) { }

        public async Task<IReadOnlyList<Address>> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        {
            // IDOR Protection: strictly by userId
            return await _set.AsNoTracking()
                             .Where(a => a.UserId == userId)
                             .OrderByDescending(a => a.IsDefault)
                             .ThenBy(a => a.Label)
                             .ToListAsync(ct);
        }

        public async Task<Address?> GetByIdAndUserAsync(Guid addressId, Guid userId, bool track = false, CancellationToken ct = default)
        {
            var q = track ? _set : _set.AsNoTracking();
            return await q.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, ct);
        }

        public async Task<Address?> GetDefaultAddressAsync(Guid userId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .FirstOrDefaultAsync(a => a.UserId == userId && a.IsDefault, ct);
        }

        public async Task SetDefaultAddressAsync(Guid addressId, Guid userId, CancellationToken ct = default)
        {
            var userAddresses = await _set.Where(a => a.UserId == userId).ToListAsync(ct);
            foreach (var addr in userAddresses)
            {
                addr.IsDefault = (addr.Id == addressId);
            }
        }
    }
}
