using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.PL.ViewModels
{
    public class ListingsFilterViewModel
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

        public bool HasActiveFilters =>
            !string.IsNullOrWhiteSpace(Query) ||
            ListingType.HasValue ||
            CategoryId.HasValue ||
            !string.IsNullOrWhiteSpace(Governorate) ||
            Condition.HasValue ||
            MinPrice.HasValue ||
            MaxPrice.HasValue;
    }

    public class ListingsIndexViewModel
    {
        public ListingsFilterViewModel Filter { get; set; } = new ListingsFilterViewModel();
        public IEnumerable<Listing> Listings { get; set; } = new List<Listing>();
        public int TotalCount { get; set; }
        public IEnumerable<Category> Categories { get; set; } = new List<Category>();
        public IEnumerable<string> Governorates { get; set; } = new List<string>();
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }

    public class ListingDetailsViewModel
    {
        public Listing Listing { get; set; } = new Listing();
        public IEnumerable<Listing> SimilarListings { get; set; } = new List<Listing>();
        public bool IsFavorited { get; set; }
        public bool IsOwner { get; set; }
        public decimal OwnerRating { get; set; } = 5.0m;
        public int OwnerReviewCount { get; set; }
    }

    public class ListingImageItemViewModel
    {
        public Guid Id { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public bool IsCover { get; set; }
        public int SortOrder { get; set; }
    }

    public class ListingFormViewModel
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = "Title is required.")]
        [StringLength(100, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 100 characters.")]
        [Display(Name = "Listing Title")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(2000, MinimumLength = 15, ErrorMessage = "Description must be at least 15 characters.")]
        [Display(Name = "Item Description")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Category is required.")]
        [Display(Name = "Category")]
        public Guid CategoryId { get; set; }

        [Required(ErrorMessage = "Condition is required.")]
        [Display(Name = "Condition")]
        public ItemCondition Condition { get; set; } = ItemCondition.Good;

        [Required(ErrorMessage = "Governorate is required.")]
        [Display(Name = "Location (Governorate)")]
        public string Governorate { get; set; } = string.Empty;

        [Required(ErrorMessage = "Listing type is required.")]
        [Display(Name = "Listing Type")]
        public ListingType ListingType { get; set; } = ListingType.Sale;

        [Range(1, 1000000, ErrorMessage = "Price must be between EGP 1 and 1,000,000.")]
        [Display(Name = "Sale Price (EGP)")]
        public decimal? Price { get; set; }

        [Display(Name = "Open to any category for swap")]
        public bool AcceptAnyCategory { get; set; } = true;

        [Display(Name = "Accepted Swap Categories")]
        public List<Guid> AcceptedCategoryIds { get; set; } = new List<Guid>();

        [StringLength(500, ErrorMessage = "Wanted description cannot exceed 500 characters.")]
        [Display(Name = "What are you looking to swap for?")]
        public string? WantedDescription { get; set; }

        [Display(Name = "Swap Price Difference")]
        public PriceDifferenceDirection PriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;

        [Display(Name = "Price Difference Amount (EGP)")]
        public decimal? CashTopUp { get; set; } = 0;

        public List<Guid> ExistingImageIds { get; set; } = new();

        public List<ListingImageItemViewModel> ExistingImages { get; set; } = new List<ListingImageItemViewModel>();

        [Display(Name = "Upload Photos (1 to 6 images)")]
        public List<IFormFile>? NewImages { get; set; }

        public IEnumerable<Category> AvailableCategories { get; set; } = new List<Category>();
        public IEnumerable<string> AvailableGovernorates { get; set; } = new List<string>();
    }

    public class MyListingItemViewModel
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

        public bool CanEdit => Status != ListingStatus.Reserved && !HasOpenOrder && Status != ListingStatus.Sold && Status != ListingStatus.Swapped;
        public bool CanDelete => Status != ListingStatus.Reserved && !HasOpenOrder;
    }

    public class MyListingsViewModel
    {
        public string ActiveTab { get; set; } = "all";
        public IEnumerable<MyListingItemViewModel> Listings { get; set; } = new List<MyListingItemViewModel>();
        public int AllCount { get; set; }
        public int ActiveCount { get; set; }
        public int ReservedCount { get; set; }
        public int SoldCount { get; set; }
        public int SwappedCount { get; set; }
        public int InactiveCount { get; set; }
    }
}
