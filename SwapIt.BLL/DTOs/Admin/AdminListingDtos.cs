using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.BLL.DTOs.Admin
{
    public class AdminListingListItemDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public ListingType ListingType { get; set; }
        public ItemCondition Condition { get; set; }
        public decimal? Price { get; set; }
        public string Governorate { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string OwnerEmail { get; set; } = string.Empty;
        public ListingStatus Status { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
        public int OpenOrdersCount { get; set; }
    }

    public class AdminListingFilterDto
    {
        public string? Search { get; set; }
        public ListingStatus? Status { get; set; }
        public Guid? CategoryId { get; set; }
        public ListingType? ListingType { get; set; }
        public string? Governorate { get; set; }
        public Guid? OwnerId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 15;
    }

    public class AdminListingActionDto
    {
        public Guid ListingId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
