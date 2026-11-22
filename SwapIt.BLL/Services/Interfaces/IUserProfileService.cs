using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.User;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IUserProfileService
    {
        Task<Result<MyProfileDto>> GetMyProfileAsync(Guid userId, CancellationToken ct = default);

        Task<Result<MyProfileDto>> UpdateProfileAsync(Guid userId, UpdateProfileDto dto, CancellationToken ct = default);

        /// <summary>
        /// Returns sanitized public profile containing only name, avatar, governorate, rating,
        /// member since, active listings, and reviews. Never exposes phone, email, or address (BR-17).
        /// </summary>
        Task<Result<PublicProfileDto>> GetPublicProfileAsync(Guid userId, CancellationToken ct = default);
    }
}
