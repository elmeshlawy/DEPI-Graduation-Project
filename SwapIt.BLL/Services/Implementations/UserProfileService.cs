using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.DTOs.User;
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
    public class UserProfileService : IUserProfileService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileStorageService _fileStorageService;

        public UserProfileService(IUnitOfWork unitOfWork, IFileStorageService fileStorageService)
        {
            _unitOfWork = unitOfWork;
            _fileStorageService = fileStorageService;
        }

        public async Task<Result<MyProfileDto>> GetMyProfileAsync(Guid userId, CancellationToken ct = default)
        {
            var user = await _unitOfWork.Repository<ApplicationUser>().GetByIdAsync(userId, ct);
            if (user == null)
                return Result<MyProfileDto>.Fail(ErrorCode.NotFound, "User not found.");

            var defaultAddress = await _unitOfWork.Addresses.GetDefaultAddressAsync(userId, ct);

            return Result<MyProfileDto>.Ok(new MyProfileDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                AvatarPath = user.AvatarPath,
                Governorate = defaultAddress?.Governorate,
                CreatedAt = user.CreatedAt
            });
        }

        public async Task<Result<MyProfileDto>> UpdateProfileAsync(Guid userId, UpdateProfileDto dto, CancellationToken ct = default)
        {
            var errors = new Dictionary<string, string[]>();

            if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Trim().Length < 2 || dto.FullName.Trim().Length > 100)
                errors["FullName"] = new[] { "Full Name must be between 2 and 100 characters." };

            if (!string.IsNullOrWhiteSpace(dto.PhoneNumber) && !PhoneRules.IsValidEgyptianPhone(dto.PhoneNumber))
                errors["PhoneNumber"] = new[] { "Please enter a valid Egyptian phone number (e.g. 01012345678)." };

            if (errors.Any())
                return Result<MyProfileDto>.Fail(ErrorCode.ValidationError, "Profile validation failed.", errors);

            var user = await _unitOfWork.Repository<ApplicationUser>().GetByIdAsync(userId, ct);
            if (user == null)
                return Result<MyProfileDto>.Fail(ErrorCode.NotFound, "User not found.");

            string? oldAvatarPath = null;
            if (dto.AvatarFile != null && dto.AvatarFile.Length > 0)
            {
                var saveResult = await _fileStorageService.SaveAsync(dto.AvatarFile, "avatars", ct);
                if (!saveResult.IsSuccess)
                    return Result<MyProfileDto>.Fail(saveResult.ErrorCode, saveResult.Message);

                oldAvatarPath = user.AvatarPath;
                user.AvatarPath = saveResult.Data;
            }

            user.FullName = dto.FullName.Trim();
            if (!string.IsNullOrWhiteSpace(dto.PhoneNumber))
            {
                user.PhoneNumber = PhoneRules.NormalizeEgyptianPhone(dto.PhoneNumber);
            }

            _unitOfWork.Repository<ApplicationUser>().Update(user);
            await _unitOfWork.SaveChangesAsync(ct);

            // Clean up old avatar if updated
            if (!string.IsNullOrWhiteSpace(oldAvatarPath) && oldAvatarPath != user.AvatarPath)
            {
                _fileStorageService.Delete(oldAvatarPath);
            }

            var defaultAddress = await _unitOfWork.Addresses.GetDefaultAddressAsync(userId, ct);

            return Result<MyProfileDto>.Ok(new MyProfileDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                AvatarPath = user.AvatarPath,
                Governorate = defaultAddress?.Governorate,
                CreatedAt = user.CreatedAt
            });
        }

        public async Task<Result<PublicProfileDto>> GetPublicProfileAsync(Guid userId, CancellationToken ct = default)
        {
            var user = await _unitOfWork.Repository<ApplicationUser>().GetByIdAsync(userId, ct);
            if (user == null || user.IsBlocked)
                return Result<PublicProfileDto>.Fail(ErrorCode.NotFound, "User not found or account is unavailable.");

            var defaultAddress = await _unitOfWork.Addresses.GetDefaultAddressAsync(userId, ct);
            var (avgRating, reviewCount) = await _unitOfWork.Reviews.GetUserRatingStatsAsync(userId, ct);
            var activeListings = await _unitOfWork.Listings.GetActiveByUserIdAsync(userId, ct);
            var reviews = await _unitOfWork.Reviews.GetReviewsForUserAsync(userId, ct);

            var listingDtos = activeListings.Select(l => new ListingCardDto
            {
                Id = l.Id,
                Title = l.Title,
                CoverImagePath = l.ListingImages.FirstOrDefault(i => i.IsCover)?.ImagePath
                                 ?? l.ListingImages.FirstOrDefault()?.ImagePath
                                 ?? "/images/placeholder.svg",
                ListingType = l.ListingType,
                Condition = l.Condition,
                Status = l.Status,
                Price = l.Price,
                WantedDescription = l.WantedDescription,
                Governorate = l.Governorate,
                CreatedAt = l.CreatedAt,
                IsFavorite = false
            }).ToList();

            var reviewDtos = reviews.Select(r => new PublicReviewDto
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                ReviewerName = r.Reviewer?.FullName ?? "SwapIt Member"
            }).ToList();

            // Strict BR-17 compliance: Zero phone, email, or street address fields
            return Result<PublicProfileDto>.Ok(new PublicProfileDto
            {
                UserId = user.Id,
                FullName = user.FullName,
                AvatarPath = user.AvatarPath,
                Governorate = defaultAddress?.Governorate,
                MemberSince = user.CreatedAt,
                Rating = avgRating,
                ReviewCount = reviewCount,
                ActiveListings = listingDtos,
                Reviews = reviewDtos
            });
        }
    }
}
