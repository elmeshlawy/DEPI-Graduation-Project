using System;

namespace SwapIt.BLL.DTOs.Admin
{
    public class AdminUserListItemDto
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

    public class AdminUsersFilterDto
    {
        public string? Search { get; set; }
        public string Status { get; set; } = "all"; // "all", "active", "blocked"
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 15;
    }

    public class BlockUserDto
    {
        public Guid UserId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
