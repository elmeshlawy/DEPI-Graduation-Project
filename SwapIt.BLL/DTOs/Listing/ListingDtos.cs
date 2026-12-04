using SwapIt.BLL.DTOs.Category;
using SwapIt.BLL.DTOs.Common;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;

namespace SwapIt.BLL.DTOs.Listing
{
    public class ListingCardDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public ListingType ListingType { get; set; }
        public ItemCondition Condition { get; set; }
        public ListingStatus Status { get; set; }
        public decimal? Price { get; set; }
        public string? WantedDescription { get; set; }
        public string Governorate { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsFavorite { get; set; }
    }

    public class ListingImageDto
    {
        public Guid Id { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public bool IsCover { get; set; }
        public int SortOrder { get; set; }
    }

    public class ListingAcceptedCategoryDto
    {
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
    }

    public class ListingDetailsDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public ItemCondition Condition { get; set; }
        public string Governorate { get; set; } = string.Empty;
        public ListingType ListingType { get; set; }
        public decimal? Price { get; set; }
        public bool AcceptAnyCategory { get; set; }
        public string? WantedDescription { get; set; }
        public PriceDifferenceDirection PriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;
        public decimal CashTopUp { get; set; }
        public ListingStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

        public IReadOnlyList<ListingImageDto> Images { get; set; } = new List<ListingImageDto>();
        public IReadOnlyList<ListingAcceptedCategoryDto> AcceptedCategories { get; set; } = new List<ListingAcceptedCategoryDto>();

        // Owner Public Information (never phone or street address!)
        public Guid OwnerId { get; set; }
        public string OwnerFullName { get; set; } = string.Empty;
        public string? OwnerAvatarPath { get; set; }
        public string OwnerGovernorate { get; set; } = string.Empty;
        public decimal OwnerRating { get; set; }
        public int OwnerReviewCount { get; set; }

        public IReadOnlyList<ListingCardDto> SimilarListings { get; set; } = new List<ListingCardDto>();

        // Server-computed contextual action flags
        public bool CanBuy { get; set; }
        public bool CanProposeSwap { get; set; }
        public bool IsOwner { get; set; }
        public bool IsAvailable { get; set; }
        public bool IsFavorite { get; set; }
    }

    public class ListingFilterDto
    {
        public string? Query { get; set; }
        public ListingType? ListingType { get; set; }
        public Guid? CategoryId { get; set; }
        public string? Governorate { get; set; }
        public ItemCondition? Condition { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string? SortBy { get; set; } = "newest";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 12;
        public Guid? ExcludeOwnerId { get; set; }
    }

    public class CreateListingDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public Guid CategoryId { get; set; }
        public ItemCondition Condition { get; set; }
        public string Governorate { get; set; } = string.Empty;
        public ListingType ListingType { get; set; }
        public decimal? Price { get; set; }
        public bool AcceptAnyCategory { get; set; } = true;
        public List<Guid> AcceptedCategoryIds { get; set; } = new();
        public string? WantedDescription { get; set; }
        public PriceDifferenceDirection? PriceDifferenceDirection { get; set; }
        public decimal CashTopUp { get; set; } = 0;
        public List<FileUploadDto> Images { get; set; } = new();
    }

    public class UpdateListingDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public Guid CategoryId { get; set; }
        public ItemCondition Condition { get; set; }
        public string Governorate { get; set; } = string.Empty;
        public ListingType ListingType { get; set; }
        public decimal? Price { get; set; }
        public bool AcceptAnyCategory { get; set; } = true;
        public List<Guid> AcceptedCategoryIds { get; set; } = new();
        public string? WantedDescription { get; set; }
        public PriceDifferenceDirection? PriceDifferenceDirection { get; set; }
        public decimal CashTopUp { get; set; } = 0;

        /// <summary>
        /// Existing image IDs that the user chose to keep.
        /// </summary>
        public List<Guid> KeepImageIds { get; set; } = new();

        /// <summary>
        /// Newly uploaded images.
        /// </summary>
        public List<FileUploadDto> NewImages { get; set; } = new();
    }

    public class MyListingItemDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public ListingType ListingType { get; set; }
        public decimal? Price { get; set; }
        public ListingStatus Status { get; set; }
        public ItemCondition Condition { get; set; }
        public string Governorate { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool HasOpenOrder { get; set; }
        public int OpenProposalsCount { get; set; }

        public bool CanEdit => Status == ListingStatus.Active && !HasOpenOrder;
        public bool CanDelete => (Status == ListingStatus.Active || Status == ListingStatus.Inactive) && !HasOpenOrder;
    }

    public class MyListingsSummaryDto
    {
        public IReadOnlyList<MyListingItemDto> Listings { get; set; } = new List<MyListingItemDto>();
        public int AllCount { get; set; }
        public int ActiveCount { get; set; }
        public int ReservedCount { get; set; }
        public int SoldCount { get; set; }
        public int SwappedCount { get; set; }
        public int InactiveCount { get; set; }
    }

    public class ListingFormOptionsDto
    {
        public IReadOnlyList<CategoryOptionDto> Categories { get; set; } = new List<CategoryOptionDto>();
        public IReadOnlyList<ItemCondition> Conditions { get; set; } = new List<ItemCondition>();
        public IReadOnlyList<string> Governorates { get; set; } = new List<string>();
        public IReadOnlyList<ListingType> ListingTypes { get; set; } = new List<ListingType>();
    }
}
