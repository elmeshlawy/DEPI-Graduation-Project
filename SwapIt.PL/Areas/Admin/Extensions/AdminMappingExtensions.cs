using SwapIt.BLL.DTOs.Admin;
using SwapIt.DAL.Models;
using SwapIt.PL.ViewModels.Admin;
using System.Collections.Generic;
using System.Linq;

namespace SwapIt.PL.Areas.Admin.Extensions
{
    public static class AdminMappingExtensions
    {
        public static AdminOrderListItemViewModel ToViewModel(this AdminOrderListItemDto dto)
        {
            return new AdminOrderListItemViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                Type = dto.Type,
                Status = dto.Status,
                PaymentMethod = dto.PaymentMethod,
                PaymentStatus = dto.PaymentStatus,
                TotalAmount = dto.TotalAmount,
                PlatformFees = dto.PlatformFees,
                PartiesSummary = dto.PartiesSummary,
                CreatedAt = dto.CreatedAt,
                CompletedAt = dto.CompletedAt
            };
        }

        public static AdminOrderPartyDetailsViewModel ToViewModel(this AdminOrderPartyDetailsDto dto)
        {
            return new AdminOrderPartyDetailsViewModel
            {
                PartyId = dto.PartyId,
                Role = dto.Role,
                UserId = dto.UserId,
                FullName = dto.FullName,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,
                AddressLabel = dto.AddressLabel,
                Street = dto.Street,
                City = dto.City,
                Governorate = dto.Governorate,
                PlatformFee = dto.PlatformFee,
                ShippingFee = dto.ShippingFee,
                AmountToPay = dto.AmountToPay,
                AmountToReceive = dto.AmountToReceive,
                DetailsConfirmed = dto.DetailsConfirmed,
                ReceiptConfirmed = dto.ReceiptConfirmed
            };
        }

        public static AdminOrderItemDetailsViewModel ToViewModel(this AdminOrderItemDetailsDto dto)
        {
            return new AdminOrderItemDetailsViewModel
            {
                ItemId = dto.ItemId,
                ListingId = dto.ListingId,
                TitleSnapshot = dto.TitleSnapshot,
                PriceSnapshot = dto.PriceSnapshot,
                ImagePath = dto.ImagePath,
                CourierName = dto.CourierName,
                TrackingNumber = dto.TrackingNumber,
                ShippedAt = dto.ShippedAt,
                DeliveredAt = dto.DeliveredAt,
                FromUserName = dto.FromUserName,
                ToUserName = dto.ToUserName
            };
        }

        public static AdminOrderDetailsViewModel ToViewModel(this AdminOrderDetailsDto dto)
        {
            return new AdminOrderDetailsViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                Type = dto.Type,
                Status = dto.Status,
                PaymentMethod = dto.PaymentMethod,
                PaymentStatus = dto.PaymentStatus,
                IsWalletManagedPayment = dto.IsWalletManagedPayment,
                PaymentLedgerSummary = dto.PaymentLedgerSummary,
                CommissionPercent = dto.CommissionPercent,
                CancelReason = dto.CancelReason,
                CancelledByName = dto.CancelledByName,
                CreatedAt = dto.CreatedAt,
                CompletedAt = dto.CompletedAt,
                CourierName = dto.CourierName,
                TrackingNumber = dto.TrackingNumber,
                InternalNote = dto.InternalNote,
                Notes = dto.Notes.Select(n => new AdminOrderNoteViewModel
                {
                    Id = n.Id,
                    OrderId = n.OrderId,
                    AdminId = n.AdminId,
                    AdminName = n.AdminName,
                    Text = n.Text,
                    CreatedAt = n.CreatedAt
                }).ToList(),
                Parties = dto.Parties.Select(p => p.ToViewModel()).ToList(),
                Items = dto.Items.Select(i => i.ToViewModel()).ToList(),
                StatusHistories = dto.StatusHistories.Select(h => new OrderStatusHistory
                {
                    Id = h.Id,
                    FromStatus = h.FromStatus,
                    ToStatus = h.ToStatus,
                    Note = h.Note,
                    ChangedAt = h.ChangedAt
                }).ToList(),
                AvailableNextStatuses = dto.AvailableNextStatuses != null ? new List<SwapIt.DAL.Models.Enums.OrderStatus>(dto.AvailableNextStatuses) : new()
            };
        }

        public static AdminCategoryListItemViewModel ToViewModel(this AdminCategoryListItemDto dto)
        {
            return new AdminCategoryListItemViewModel
            {
                Id = dto.Id,
                Name = dto.Name,
                IsActive = dto.IsActive,
                ListingsCount = dto.ListingsCount
            };
        }

        public static AdminCategoryFormViewModel ToFormViewModel(this AdminCategoryListItemDto dto)
        {
            return new AdminCategoryFormViewModel
            {
                Id = dto.Id,
                Name = dto.Name,
                IsActive = dto.IsActive
            };
        }

        public static AdminFeeSettingsViewModel ToViewModel(this AdminFeeSettingsDto dto)
        {
            return new AdminFeeSettingsViewModel
            {
                Id = dto.Id,
                SwapFeePerParty = dto.SwapFeePerParty,
                SaleCommissionPercent = dto.SaleCommissionPercent,
                ShippingFee = dto.ShippingFee,
                UpdatedAt = dto.UpdatedAt,
                UpdatedByAdminName = dto.UpdatedByAdminName
            };
        }

        public static AdminUserListItemViewModel ToViewModel(this AdminUserListItemDto dto)
        {
            return new AdminUserListItemViewModel
            {
                Id = dto.Id,
                FullName = dto.FullName,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,
                AvatarPath = dto.AvatarPath,
                IsBlocked = dto.IsBlocked,
                IsAdmin = dto.IsAdmin,
                CreatedAt = dto.CreatedAt,
                ActiveListingsCount = dto.ActiveListingsCount,
                OrdersCount = dto.OrdersCount,
                RatingAverage = dto.RatingAverage
            };
        }

        public static AdminListingListItemViewModel ToViewModel(this AdminListingListItemDto dto)
        {
            return new AdminListingListItemViewModel
            {
                Id = dto.Id,
                Title = dto.Title,
                ImagePath = dto.ImagePath,
                CategoryName = dto.CategoryName,
                ListingType = dto.ListingType,
                Condition = dto.Condition,
                Price = dto.Price,
                Governorate = dto.Governorate,
                OwnerName = dto.OwnerName,
                OwnerEmail = dto.OwnerEmail,
                Status = dto.Status,
                IsDeleted = dto.IsDeleted,
                CreatedAt = dto.CreatedAt,
                OpenOrdersCount = dto.OpenOrdersCount
            };
        }

        public static AdminRevenueOrderItemViewModel ToViewModel(this AdminRevenueOrderItemDto dto)
        {
            return new AdminRevenueOrderItemViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                Type = dto.Type,
                OrderTotal = dto.OrderTotal,
                PlatformFeeEarned = dto.PlatformFeeEarned,
                ShippingFee = dto.ShippingFee,
                CompletedAt = dto.CompletedAt,
                PartiesSummary = dto.PartiesSummary
            };
        }

        public static AdminRevenueReportViewModel ToViewModel(this AdminRevenueReportDto dto)
        {
            return new AdminRevenueReportViewModel
            {
                FromDate = dto.FromDate,
                ToDate = dto.ToDate,
                TotalOrdersCompleted = dto.TotalOrdersCompleted,
                TotalGMV = dto.TotalGMV,
                TotalCommissionEarned = dto.TotalCommissionEarned,
                TotalSwapFeesEarned = dto.TotalSwapFeesEarned,
                TotalNetRevenue = dto.TotalNetRevenue,
                Orders = dto.Orders.Select(o => o.ToViewModel()).ToList(),
                ChartLabels = dto.ChartLabels != null ? new List<string>(dto.ChartLabels) : new(),
                ChartRevenue = dto.ChartRevenue != null ? new List<decimal>(dto.ChartRevenue) : new(),
                ChartOrderCounts = dto.ChartOrderCounts != null ? new List<int>(dto.ChartOrderCounts) : new()
            };
        }

        public static AdminAuditLogItemViewModel ToViewModel(this AuditLogItemDto dto)
        {
            return new AdminAuditLogItemViewModel
            {
                Id = dto.Id,
                AdminUserName = dto.AdminUserName,
                AdminEmail = dto.AdminEmail,
                Action = dto.Action,
                EntityType = dto.EntityType,
                EntityId = dto.EntityId,
                OldValue = dto.OldValue,
                NewValue = dto.NewValue,
                Reason = dto.Reason,
                CreatedAt = dto.CreatedAt
            };
        }

        public static AdminDashboardViewModel ToViewModel(this AdminDashboardDto dto)
        {
            return new AdminDashboardViewModel
            {
                TotalUsers = dto.TotalUsers,
                ActiveListings = dto.ActiveListings,
                OrdersWaitingAction = dto.OrdersWaitingAction,
                TotalFeesEarned = dto.TotalFeesEarned,
                OrdersByStatus = dto.OrdersByStatus != null ? new Dictionary<SwapIt.DAL.Models.Enums.OrderStatus, int>(dto.OrdersByStatus) : new(),
                RecentOrders = dto.RecentOrders.Select(o => o.ToViewModel()).ToList(),
                ChartLabels = dto.ChartLabels != null ? new List<string>(dto.ChartLabels) : new(),
                MonthlyOrderCounts = dto.MonthlyOrderCounts != null ? new List<int>(dto.MonthlyOrderCounts) : new(),
                MonthlyRevenue = dto.MonthlyRevenue != null ? new List<decimal>(dto.MonthlyRevenue) : new()
            };
        }

        public static AdminReportListItemViewModel ToViewModel(this AdminReportListItemDto dto)
        {
            return new AdminReportListItemViewModel
            {
                Id = dto.Id,
                TargetType = dto.TargetType,
                TargetId = dto.TargetId,
                TargetTitleOrName = dto.TargetTitleOrName,
                TargetLink = dto.TargetLink,
                ReporterId = dto.ReporterId,
                ReporterName = dto.ReporterName,
                ReporterEmail = dto.ReporterEmail,
                Reason = dto.Reason,
                Description = dto.Description,
                Status = dto.Status,
                CreatedAt = dto.CreatedAt,
                ReviewedByAdminName = dto.ReviewedByAdminName,
                ReviewedAt = dto.ReviewedAt,
                AdminNote = dto.AdminNote
            };
        }
    }
}
