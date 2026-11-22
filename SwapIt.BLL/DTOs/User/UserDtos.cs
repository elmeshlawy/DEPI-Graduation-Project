using SwapIt.BLL.DTOs.Common;
using SwapIt.BLL.DTOs.Listing;
using System;
using System.Collections.Generic;

namespace SwapIt.BLL.DTOs.User
{
    public class MyProfileDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? AvatarPath { get; set; }
        public string? Governorate { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class UpdateProfileDto
    {
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public FileUploadDto? AvatarFile { get; set; }
    }

    /// <summary>
    /// Public seller profile DTO. MUST NOT contain phone, email, or street address (BR-17).
    /// </summary>
    public class PublicProfileDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? AvatarPath { get; set; }
        public string? Governorate { get; set; }
        public DateTime MemberSince { get; set; }
        public decimal Rating { get; set; }
        public int ReviewCount { get; set; }
        public IReadOnlyList<ListingCardDto> ActiveListings { get; set; } = new List<ListingCardDto>();
        public IReadOnlyList<PublicReviewDto> Reviews { get; set; } = new List<PublicReviewDto>();
    }

    public class PublicReviewDto
    {
        public Guid Id { get; set; }
        public byte Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ReviewerName { get; set; } = string.Empty;
    }
}
