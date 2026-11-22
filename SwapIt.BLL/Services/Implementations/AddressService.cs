using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Address;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class AddressService : IAddressService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AddressService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<IReadOnlyList<AddressDto>>> ListAsync(Guid userId, CancellationToken ct = default)
        {
            var addresses = await _unitOfWork.Addresses.GetByUserIdAsync(userId, ct);
            var dtos = addresses.Select(MapToDto).ToList();
            return Result<IReadOnlyList<AddressDto>>.Ok(dtos);
        }

        public async Task<Result<AddressDto>> GetAsync(Guid id, Guid userId, CancellationToken ct = default)
        {
            // IDOR Protection: returns NotFound if address does not belong to user
            var address = await _unitOfWork.Addresses.GetByIdAndUserAsync(id, userId, track: false, ct);
            if (address == null)
                return Result<AddressDto>.Fail(ErrorCode.NotFound, "Address not found.");

            return Result<AddressDto>.Ok(MapToDto(address));
        }

        public async Task<Result<AddressDto>> CreateAsync(Guid userId, AddressDto dto, CancellationToken ct = default)
        {
            var validation = ValidateAddress(dto);
            if (!validation.IsSuccess)
                return Result<AddressDto>.Fail(validation.ErrorCode, validation.Message, validation.Errors);

            var existingAddresses = await _unitOfWork.Addresses.GetByUserIdAsync(userId, ct);
            var isFirst = !existingAddresses.Any();

            // First address becomes default automatically
            var makeDefault = isFirst || dto.IsDefault;

            var entity = new Address
            {
                UserId = userId,
                Label = dto.Label.Trim(),
                Governorate = dto.Governorate.Trim(),
                City = dto.City.Trim(),
                Street = dto.Street.Trim(),
                PhoneNumber = PhoneRules.NormalizeEgyptianPhone(dto.PhoneNumber),
                IsDefault = makeDefault
            };

            await _unitOfWork.Addresses.AddAsync(entity, ct);

            if (makeDefault && !isFirst)
            {
                await _unitOfWork.Addresses.SetDefaultAddressAsync(entity.Id, userId, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            return Result<AddressDto>.Ok(MapToDto(entity));
        }

        public async Task<Result<AddressDto>> UpdateAsync(Guid userId, Guid id, AddressDto dto, CancellationToken ct = default)
        {
            var validation = ValidateAddress(dto);
            if (!validation.IsSuccess)
                return Result<AddressDto>.Fail(validation.ErrorCode, validation.Message, validation.Errors);

            // IDOR Protection: must belong to current user
            var entity = await _unitOfWork.Addresses.GetByIdAndUserAsync(id, userId, track: true, ct);
            if (entity == null)
                return Result<AddressDto>.Fail(ErrorCode.NotFound, "Address not found.");

            entity.Label = dto.Label.Trim();
            entity.Governorate = dto.Governorate.Trim();
            entity.City = dto.City.Trim();
            entity.Street = dto.Street.Trim();
            entity.PhoneNumber = PhoneRules.NormalizeEgyptianPhone(dto.PhoneNumber);

            if (dto.IsDefault && !entity.IsDefault)
            {
                await _unitOfWork.Addresses.SetDefaultAddressAsync(id, userId, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            return Result<AddressDto>.Ok(MapToDto(entity));
        }

        public async Task<Result> DeleteAsync(Guid userId, Guid id, CancellationToken ct = default)
        {
            // IDOR Protection: must belong to current user
            var entity = await _unitOfWork.Addresses.GetByIdAndUserAsync(id, userId, track: true, ct);
            if (entity == null)
                return Result.Fail(ErrorCode.NotFound, "Address not found.");

            var wasDefault = entity.IsDefault;
            _unitOfWork.Addresses.Remove(entity);
            await _unitOfWork.SaveChangesAsync(ct);

            // If deleting the default address, promote another one
            if (wasDefault)
            {
                var remaining = await _unitOfWork.Addresses.GetByUserIdAsync(userId, ct);
                if (remaining.Any())
                {
                    await _unitOfWork.Addresses.SetDefaultAddressAsync(remaining[0].Id, userId, ct);
                    await _unitOfWork.SaveChangesAsync(ct);
                }
            }

            return Result.Ok();
        }

        public async Task<Result> SetDefaultAsync(Guid userId, Guid id, CancellationToken ct = default)
        {
            // IDOR Protection: must belong to current user
            var entity = await _unitOfWork.Addresses.GetByIdAndUserAsync(id, userId, track: false, ct);
            if (entity == null)
                return Result.Fail(ErrorCode.NotFound, "Address not found.");

            await _unitOfWork.Addresses.SetDefaultAddressAsync(id, userId, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public AddressSnapshotDto BuildSnapshot(AddressDto address)
        {
            return new AddressSnapshotDto
            {
                Label = address.Label,
                Governorate = address.Governorate,
                City = address.City,
                Street = address.Street,
                PhoneNumber = address.PhoneNumber
            };
        }

        public AddressSnapshotDto BuildSnapshot(Address address)
        {
            return new AddressSnapshotDto
            {
                Label = address.Label,
                Governorate = address.Governorate,
                City = address.City,
                Street = address.Street,
                PhoneNumber = address.PhoneNumber
            };
        }

        public async Task<bool> HasAnyAddressAsync(Guid userId, CancellationToken ct = default)
        {
            return await _unitOfWork.Addresses.ExistsAsync(a => a.UserId == userId, ct);
        }

        private static Result ValidateAddress(AddressDto dto)
        {
            var errors = new Dictionary<string, string[]>();

            if (string.IsNullOrWhiteSpace(dto.Label) || dto.Label.Trim().Length > 50)
                errors["Label"] = new[] { "Label is required and must not exceed 50 characters." };

            if (string.IsNullOrWhiteSpace(dto.Governorate) || !EgyptGovernorates.IsValid(dto.Governorate))
                errors["Governorate"] = new[] { "A valid Egyptian governorate is required." };

            if (string.IsNullOrWhiteSpace(dto.City) || dto.City.Trim().Length > 50)
                errors["City"] = new[] { "City is required and must not exceed 50 characters." };

            if (string.IsNullOrWhiteSpace(dto.Street) || dto.Street.Trim().Length > 200)
                errors["Street"] = new[] { "Street address is required and must not exceed 200 characters." };

            if (string.IsNullOrWhiteSpace(dto.PhoneNumber) || !PhoneRules.IsValidEgyptianPhone(dto.PhoneNumber))
                errors["PhoneNumber"] = new[] { "Please provide a valid Egyptian phone number (e.g., 01012345678)." };

            if (errors.Any())
                return Result.Fail(ErrorCode.ValidationError, "Address validation failed.", errors);

            return Result.Ok();
        }

        private static AddressDto MapToDto(Address a) => new()
        {
            Id = a.Id,
            Label = a.Label,
            Governorate = a.Governorate,
            City = a.City,
            Street = a.Street,
            PhoneNumber = a.PhoneNumber,
            IsDefault = a.IsDefault
        };
    }
}
