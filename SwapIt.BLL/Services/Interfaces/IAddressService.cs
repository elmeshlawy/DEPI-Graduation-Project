using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Address;
using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IAddressService
    {
        Task<Result<IReadOnlyList<AddressDto>>> ListAsync(Guid userId, CancellationToken ct = default);

        Task<Result<AddressDto>> GetAsync(Guid id, Guid userId, CancellationToken ct = default);

        Task<Result<AddressDto>> CreateAsync(Guid userId, AddressDto dto, CancellationToken ct = default);

        Task<Result<AddressDto>> UpdateAsync(Guid userId, Guid id, AddressDto dto, CancellationToken ct = default);

        Task<Result> DeleteAsync(Guid userId, Guid id, CancellationToken ct = default);

        Task<Result> SetDefaultAsync(Guid userId, Guid id, CancellationToken ct = default);

        AddressSnapshotDto BuildSnapshot(AddressDto address);

        AddressSnapshotDto BuildSnapshot(Address address);

        Task<bool> HasAnyAddressAsync(Guid userId, CancellationToken ct = default);
    }
}
