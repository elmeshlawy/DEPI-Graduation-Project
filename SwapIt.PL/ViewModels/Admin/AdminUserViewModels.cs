using System;
using System.Collections.Generic;

namespace SwapIt.PL.ViewModels.Admin
{
    public class AdminUserListItemViewModel
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? AvatarPath { get; set; }
        public bool IsBlocked { get; set; }
        public bool IsAdmin { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ActiveListingsCount { get; set; }
        public int OrdersCount { get; set; }
        public decimal RatingAverage { get; set; } = 5.0m;
    }

    public class AdminUsersIndexViewModel
    {
        public string? Search { get; set; }
        public string Status { get; set; } = "all";
        public IEnumerable<AdminUserListItemViewModel> Users { get; set; } = new List<AdminUserListItemViewModel>();
        public Guid CurrentAdminId { get; set; }
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }
}
