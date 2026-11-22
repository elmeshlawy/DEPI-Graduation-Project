using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.PL.ViewModels.Admin
{
    public class AdminListingListItemViewModel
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

    public class AdminListingsFilterViewModel
    {
        [Display(Name = "Search Title or Description")]
        public string? Search { get; set; }

        [Display(Name = "Status")]
        public ListingStatus? Status { get; set; }

        [Display(Name = "Category")]
        public Guid? CategoryId { get; set; }
        public ListingType? ListingType { get; set; }

        [Display(Name = "Governorate")]
        public string? Governorate { get; set; }

        public int Page { get; set; } = 1;
    }

    public class AdminListingsIndexViewModel
    {
        public AdminListingsFilterViewModel Filter { get; set; } = new AdminListingsFilterViewModel();
        public IEnumerable<AdminListingListItemViewModel> Listings { get; set; } = new List<AdminListingListItemViewModel>();
        public IEnumerable<Category> Categories { get; set; } = new List<Category>();
        public int TotalListings { get; set; }
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }

    public class AdminListingActionInputModel
    {
        [Required]
        public Guid ListingId { get; set; }

        [Required(ErrorMessage = "Please provide an action reason.")]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "Reason must be between 5 and 500 characters.")]
        [Display(Name = "Reason for Action")]
        public string Reason { get; set; } = string.Empty;
    }
}
