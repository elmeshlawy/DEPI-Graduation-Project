using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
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
    public class AdminCategoryService : IAdminCategoryService
    {
        private readonly IUnitOfWork _uow;
        private readonly IAuditService _auditService;
        private readonly IIdentityBridge _identityBridge;

        public AdminCategoryService(
            IUnitOfWork uow,
            IAuditService auditService,
            IIdentityBridge identityBridge)
        {
            _uow = uow;
            _auditService = auditService;
            _identityBridge = identityBridge;
        }

        public async Task<Result<IReadOnlyList<AdminCategoryListItemDto>>> GetAllAsync(Guid adminId, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<IReadOnlyList<AdminCategoryListItemDto>>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var categories = await _uow.Categories.Query()
                .Include(c => c.Listings)
                .OrderBy(c => c.Name)
                .ToListAsync(ct);

            var dtos = categories.Select(c => new AdminCategoryListItemDto
            {
                Id = c.Id,
                Name = c.Name,
                IsActive = c.IsActive,
                ListingsCount = c.Listings.Count(l => !l.IsDeleted)
            }).ToList();

            return Result.Ok<IReadOnlyList<AdminCategoryListItemDto>>(dtos);
        }

        public async Task<Result<AdminCategoryListItemDto>> GetByIdAsync(Guid adminId, Guid id, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<AdminCategoryListItemDto>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var category = await _uow.Categories.Query()
                .Include(c => c.Listings)
                .FirstOrDefaultAsync(c => c.Id == id, ct);

            if (category == null)
            {
                return Result.Fail<AdminCategoryListItemDto>(ErrorCode.NotFound, "Category not found.");
            }

            var dto = new AdminCategoryListItemDto
            {
                Id = category.Id,
                Name = category.Name,
                IsActive = category.IsActive,
                ListingsCount = category.Listings.Count(l => !l.IsDeleted)
            };

            return Result.Ok(dto);
        }

        public async Task<Result<Guid>> CreateAsync(Guid adminId, CreateCategoryDto dto, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<Guid>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Trim().Length < 2 || dto.Name.Trim().Length > 100)
            {
                return Result.Fail<Guid>(ErrorCode.ValidationError, "Category name must be between 2 and 100 characters.");
            }

            var trimmedName = dto.Name.Trim();
            var exists = await _uow.Categories.Query()
                .AnyAsync(c => c.Name.ToLower() == trimmedName.ToLower(), ct);

            if (exists)
            {
                return Result.Fail<Guid>(ErrorCode.Conflict, $"A category with the name '{trimmedName}' already exists.");
            }

            var category = new Category
            {
                Id = Guid.NewGuid(),
                Name = trimmedName,
                IsActive = dto.IsActive
            };

            await _uow.Categories.AddAsync(category, ct);

            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "CreateCategory",
                EntityType = "Category",
                EntityId = category.Id.ToString(),
                NewValue = $"Name: {category.Name}, IsActive: {category.IsActive}",
                Reason = "Admin created category",
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok(category.Id);
        }

        public async Task<Result> UpdateAsync(Guid adminId, UpdateCategoryDto dto, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Trim().Length < 2 || dto.Name.Trim().Length > 100)
            {
                return Result.Fail(ErrorCode.ValidationError, "Category name must be between 2 and 100 characters.");
            }

            var category = await _uow.Categories.GetByIdAsync(dto.Id, ct);
            if (category == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Category not found.");
            }

            var trimmedName = dto.Name.Trim();
            var existsOther = await _uow.Categories.Query()
                .AnyAsync(c => c.Id != dto.Id && c.Name.ToLower() == trimmedName.ToLower(), ct);

            if (existsOther)
            {
                return Result.Fail(ErrorCode.Conflict, $"Another category with the name '{trimmedName}' already exists.");
            }

            var oldValue = $"Name: {category.Name}, IsActive: {category.IsActive}";
            category.Name = trimmedName;
            category.IsActive = dto.IsActive;
            var newValue = $"Name: {category.Name}, IsActive: {category.IsActive}";

            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "UpdateCategory",
                EntityType = "Category",
                EntityId = category.Id.ToString(),
                OldValue = oldValue,
                NewValue = newValue,
                Reason = "Admin updated category",
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result<bool>> ToggleActiveAsync(Guid adminId, Guid id, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync<bool>(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var category = await _uow.Categories.GetByIdAsync(id, ct);
            if (category == null)
            {
                return Result.Fail<bool>(ErrorCode.NotFound, "Category not found.");
            }

            var oldStatus = category.IsActive;
            category.IsActive = !category.IsActive;

            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "ToggleCategoryActive",
                EntityType = "Category",
                EntityId = category.Id.ToString(),
                OldValue = oldStatus.ToString(),
                NewValue = category.IsActive.ToString(),
                Reason = "Admin toggled category active status",
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok(category.IsActive);
        }

        public async Task<Result> DeleteAsync(Guid adminId, Guid id, CancellationToken ct = default)
        {
            var guard = await AdminGuard.EnsureAdminAsync(_identityBridge, adminId);
            if (!guard.IsSuccess)
            {
                return guard;
            }

            var category = await _uow.Categories.GetByIdAsync(id, ct);
            if (category == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Category not found.");
            }

            var listingCount = await _uow.Categories.GetListingCountAsync(id, ct);
            if (listingCount > 0)
            {
                return Result.Fail(ErrorCode.InvalidOperation, $"Category '{category.Name}' contains {listingCount} listings and cannot be deleted. You can deactivate it instead to hide it from marketplace browsing.");
            }

            _uow.Categories.Remove(category);

            await _auditService.LogActionAsync(new CreateAuditLogDto
            {
                Action = "DeleteCategory",
                EntityType = "Category",
                EntityId = id.ToString(),
                OldValue = category.Name,
                Reason = "Admin deleted unused category",
                AdminUserId = adminId
            }, ct);

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }
    }
}
