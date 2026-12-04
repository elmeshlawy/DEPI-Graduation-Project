using SwapIt.BLL.DTOs.Address;
using SwapIt.BLL.DTOs.Category;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.DTOs.Notification;
using SwapIt.BLL.DTOs.Order;
using SwapIt.BLL.DTOs.Swap;
using SwapIt.BLL.DTOs.User;
using SwapIt.DAL.Models;
using SwapIt.PL.ViewModels;
using System.Collections.Generic;
using System.Linq;

namespace SwapIt.PL.Extensions
{
    public static class MappingExtensions
    {
        public static Listing ToEntity(this ListingCardDto dto)
        {
            var listing = new Listing
            {
                Id = dto.Id,
                Title = dto.Title,
                ListingType = dto.ListingType,
                Condition = dto.Condition,
                Status = dto.Status,
                Price = dto.Price,
                WantedDescription = dto.WantedDescription,
                Governorate = dto.Governorate,
                CreatedAt = dto.CreatedAt
            };

            if (!string.IsNullOrEmpty(dto.CoverImagePath))
            {
                listing.ListingImages.Add(new ListingImage
                {
                    Id = System.Guid.NewGuid(),
                    ListingId = dto.Id,
                    ImagePath = dto.CoverImagePath,
                    IsCover = true,
                    SortOrder = 0
                });
            }

            return listing;
        }

        public static Listing ToEntity(this ListingDetailsDto dto)
        {
            var listing = new Listing
            {
                Id = dto.Id,
                Title = dto.Title,
                Description = dto.Description,
                CategoryId = dto.CategoryId,
                Condition = dto.Condition,
                Governorate = dto.Governorate,
                ListingType = dto.ListingType,
                Price = dto.Price,
                AcceptAnyCategory = dto.AcceptAnyCategory,
                WantedDescription = dto.WantedDescription,
                PriceDifferenceDirection = dto.PriceDifferenceDirection,
                CashTopUp = dto.CashTopUp,
                Status = dto.Status,
                CreatedAt = dto.CreatedAt,
                OwnerId = dto.OwnerId,
                Owner = new ApplicationUser
                {
                    Id = dto.OwnerId,
                    FullName = dto.OwnerFullName,
                    AvatarPath = dto.OwnerAvatarPath
                },
                Category = new Category
                {
                    Id = dto.CategoryId,
                    Name = dto.CategoryName,
                    IsActive = true
                }
            };

            foreach (var img in dto.Images)
            {
                listing.ListingImages.Add(new ListingImage
                {
                    Id = img.Id,
                    ListingId = dto.Id,
                    ImagePath = img.ImagePath,
                    IsCover = img.IsCover,
                    SortOrder = img.SortOrder
                });
            }

            foreach (var ac in dto.AcceptedCategories)
            {
                listing.ListingAcceptedCategories.Add(new ListingAcceptedCategory
                {
                    ListingId = dto.Id,
                    CategoryId = ac.CategoryId,
                    Category = new Category
                    {
                        Id = ac.CategoryId,
                        Name = ac.CategoryName,
                        IsActive = true
                    }
                });
            }

            return listing;
        }

        public static Category ToEntity(this CategoryDto dto)
        {
            return new Category
            {
                Id = dto.Id,
                Name = dto.Name,
                IsActive = dto.IsActive
            };
        }

        public static Address ToEntity(this AddressDto dto)
        {
            return new Address
            {
                Id = dto.Id ?? System.Guid.Empty,
                Label = dto.Label,
                Governorate = dto.Governorate,
                City = dto.City,
                Street = dto.Street,
                PhoneNumber = dto.PhoneNumber,
                IsDefault = dto.IsDefault
            };
        }

        public static AddressFormViewModel ToFormViewModel(this AddressDto dto)
        {
            return new AddressFormViewModel
            {
                Id = dto.Id ?? System.Guid.Empty,
                Label = dto.Label,
                Governorate = dto.Governorate,
                City = dto.City,
                Street = dto.Street,
                PhoneNumber = dto.PhoneNumber,
                IsDefault = dto.IsDefault
            };
        }

        public static Notification ToEntity(this NotificationDto dto)
        {
            return new Notification
            {
                Id = dto.Id,
                Type = dto.Type,
                Title = dto.Title,
                Message = dto.Message,
                IsRead = dto.IsRead,
                RelatedEntityType = dto.RelatedEntityType,
                RelatedEntityId = dto.RelatedEntityId,
                CreatedAt = dto.CreatedAt
            };
        }

        public static MyListingItemViewModel ToViewModel(this MyListingItemDto dto)
        {
            return new MyListingItemViewModel
            {
                Id = dto.Id,
                Title = dto.Title,
                CoverImagePath = dto.CoverImagePath,
                ListingType = dto.ListingType,
                Price = dto.Price,
                Status = dto.Status,
                Condition = dto.Condition,
                Governorate = dto.Governorate,
                CreatedAt = dto.CreatedAt,
                HasOpenOrder = dto.HasOpenOrder,
                OpenProposalsCount = dto.OpenProposalsCount
            };
        }

        public static BuyerOrderSummaryViewModel ToViewModel(this BuyerOrderSummaryDto dto)
        {
            return new BuyerOrderSummaryViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                ListingId = dto.ListingId,
                TitleSnapshot = dto.TitleSnapshot,
                CoverImagePath = dto.CoverImagePath,
                PriceSnapshot = dto.PriceSnapshot,
                ShippingFee = dto.ShippingFee,
                TotalPaid = dto.TotalPaid,
                Status = dto.Status,
                PaymentStatus = dto.PaymentStatus,
                CourierName = dto.CourierName,
                TrackingNumber = dto.TrackingNumber,
                CreatedAt = dto.CreatedAt
            };
        }

        public static SellerOrderSummaryViewModel ToViewModel(this SellerOrderSummaryDto dto)
        {
            return new SellerOrderSummaryViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                ListingId = dto.ListingId,
                TitleSnapshot = dto.TitleSnapshot,
                CoverImagePath = dto.CoverImagePath,
                ItemPrice = dto.ItemPrice,
                CommissionPercent = dto.CommissionPercent,
                CommissionAmount = dto.CommissionAmount,
                NetEarnings = dto.NetEarnings,
                Status = dto.Status,
                BuyerName = dto.BuyerName,
                CreatedAt = dto.CreatedAt
            };
        }

        public static SwapProposalItemViewModel ToViewModel(this SwapProposalItemDto dto)
        {
            return new SwapProposalItemViewModel
            {
                ProposalId = dto.ProposalId,
                Status = dto.Status,
                Message = dto.Message,
                PriceDifferenceDirection = dto.PriceDifferenceDirection,
                CashTopUp = dto.CashTopUp,
                CreatedAt = dto.CreatedAt,
                RespondedAt = dto.RespondedAt,
                ResponseReason = dto.ResponseReason,
                OfferedListingId = dto.OfferedListingId,
                OfferedTitle = dto.OfferedTitle,
                OfferedImagePath = dto.OfferedImagePath,
                OfferedCondition = dto.OfferedCondition,
                TargetListingId = dto.TargetListingId,
                TargetTitle = dto.TargetTitle,
                TargetImagePath = dto.TargetImagePath,
                OtherUserName = dto.OtherUserName,
                OtherUserRating = dto.OtherUserRating,
                OtherUserGovernorate = dto.OtherUserGovernorate
            };
        }

        public static SelectableSwapListingViewModel ToViewModel(this SelectableSwapListingDto dto)
        {
            return new SelectableSwapListingViewModel
            {
                Listing = dto.Listing.ToEntity(),
                IsEligible = dto.IsEligible,
                IneligibleReason = dto.IneligibleReason
            };
        }

        public static OrderStatusHistory ToEntity(this OrderStatusHistoryDto dto)
        {
            return new OrderStatusHistory
            {
                Id = dto.Id,
                FromStatus = dto.FromStatus,
                ToStatus = dto.ToStatus,
                Note = dto.Note,
                ChangedAt = dto.ChangedAt
            };
        }

        public static SellerOrderDetailsViewModel ToViewModel(this SellerOrderDetailsDto dto)
        {
            return new SellerOrderDetailsViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                Status = dto.Status,
                PaymentStatus = dto.PaymentStatus,
                CreatedAt = dto.CreatedAt,
                ListingId = dto.ListingId,
                TitleSnapshot = dto.TitleSnapshot,
                CoverImagePath = dto.CoverImagePath,
                ItemPrice = dto.ItemPrice,
                CommissionPercent = dto.CommissionPercent,
                CommissionAmount = dto.CommissionAmount,
                NetEarnings = dto.NetEarnings,
                BuyerName = dto.BuyerName,
                BuyerGovernorate = dto.BuyerGovernorate,
                CourierName = dto.CourierName,
                TrackingNumber = dto.TrackingNumber,
                ShippedAt = dto.ShippedAt,
                DeliveredAt = dto.DeliveredAt,
                CompletedAt = dto.CompletedAt,
                CancelReason = dto.CancelReason,
                ProblemNote = dto.ProblemNote,
                BuyerReceiptConfirmed = dto.BuyerReceiptConfirmed,
                WalletCreditedAmount = dto.WalletCreditedAmount,
                StatusHistories = dto.StatusHistories.Select(h => h.ToEntity()).ToList()
            };
        }

        public static SaleTransactionViewModel ToTransactionViewModel(this BuyerOrderDetailsDto dto, bool hasReviewed = false)
        {
            return new SaleTransactionViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                IsSellerView = false,
                Status = dto.Status,
                PaymentStatus = dto.PaymentStatus,
                PaymentMethod = dto.PaymentMethod,
                CreatedAt = dto.CreatedAt,
                ShippedAt = dto.ShippedAt,
                DeliveredAt = dto.DeliveredAt,
                CompletedAt = dto.CompletedAt,
                CancelReason = dto.CancelReason,
                ProblemNote = dto.ProblemNote,
                ListingId = dto.ListingId,
                TitleSnapshot = dto.TitleSnapshot,
                CoverImagePath = dto.CoverImagePath,
                ItemPrice = dto.PriceSnapshot ?? 0m,
                ShippingFee = dto.ShippingFee,
                TotalPaid = dto.TotalPaid,
                WalletPaidAmount = dto.WalletPaidAmount,
                WalletRefundedAmount = dto.WalletRefundedAmount,
                PartnerName = dto.SellerName,
                PartnerGovernorate = dto.SellerGovernorate,
                PartnerRating = dto.SellerRating,
                DeliveryAddress = dto.DeliveryAddress,
                DeliveryGovernorate = dto.DeliveryGovernorate,
                CourierName = dto.CourierName,
                TrackingNumber = dto.TrackingNumber,
                BuyerReceiptConfirmed = dto.ReceiptConfirmed,
                HasReviewed = hasReviewed || dto.HasReviewed,
                StatusHistories = dto.StatusHistories.Select(h => h.ToEntity()).ToList()
            };
        }

        public static SaleTransactionViewModel ToTransactionViewModel(this SellerOrderDetailsDto dto)
        {
            return new SaleTransactionViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                IsSellerView = true,
                Status = dto.Status,
                PaymentStatus = dto.PaymentStatus,
                PaymentMethod = DAL.Models.Enums.PaymentMethod.Wallet,
                CreatedAt = dto.CreatedAt,
                ShippedAt = dto.ShippedAt,
                DeliveredAt = dto.DeliveredAt,
                CompletedAt = dto.CompletedAt,
                CancelReason = dto.CancelReason,
                ProblemNote = dto.ProblemNote,
                ListingId = dto.ListingId,
                TitleSnapshot = dto.TitleSnapshot,
                CoverImagePath = dto.CoverImagePath,
                ItemPrice = dto.ItemPrice,
                CommissionPercent = dto.CommissionPercent,
                CommissionAmount = dto.CommissionAmount,
                NetEarnings = dto.NetEarnings,
                WalletCreditedAmount = dto.WalletCreditedAmount,
                PartnerName = dto.BuyerName,
                PartnerGovernorate = dto.BuyerGovernorate,
                CourierName = dto.CourierName,
                TrackingNumber = dto.TrackingNumber,
                BuyerReceiptConfirmed = dto.BuyerReceiptConfirmed,
                StatusHistories = dto.StatusHistories.Select(h => h.ToEntity()).ToList()
            };
        }

        public static ProposeSwapViewModel ToViewModel(this ProposeSwapContextDto dto)
        {
            return new ProposeSwapViewModel
            {
                TargetListingId = dto.TargetListingId,
                TargetListingTitle = dto.TargetListingTitle,
                TargetListingImagePath = dto.TargetListingImagePath,
                TargetCondition = dto.TargetCondition,
                TargetGovernorate = dto.TargetGovernorate,
                TargetWantedDescription = dto.TargetWantedDescription,
                TargetPriceDifferenceDirection = dto.TargetPriceDifferenceDirection,
                TargetCashTopUpRequested = dto.TargetCashTopUpRequested,
                TargetOwnerName = dto.TargetOwnerName,
                TargetOwnerRating = dto.TargetOwnerRating,
                TargetAcceptAnyCategory = dto.TargetAcceptAnyCategory,
                TargetAcceptedCategoryIds = dto.TargetAcceptedCategoryIds != null ? new List<System.Guid>(dto.TargetAcceptedCategoryIds) : new List<System.Guid>(),
                TargetAcceptedCategoryNames = dto.TargetAcceptedCategoryNames != null ? new List<string>(dto.TargetAcceptedCategoryNames) : new List<string>(),
                MyActiveListings = dto.MyActiveListings.Select(l => l.ToViewModel()).ToList()
            };
        }

        public static SwapOrderConfirmViewModel ToViewModel(this SwapOrderConfirmContextDto dto)
        {
            return new SwapOrderConfirmViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                MyRole = dto.MyRole,
                MyItemTitle = dto.MyItemTitle,
                MyItemImagePath = dto.MyItemImagePath,
                OtherItemTitle = dto.OtherItemTitle,
                OtherItemImagePath = dto.OtherItemImagePath,
                OtherUserName = dto.OtherUserName,
                OtherUserRating = dto.OtherUserRating,
                MyConfirmed = dto.MyConfirmed,
                OtherPartyConfirmed = dto.OtherPartyConfirmed,
                SwapPlatformFee = dto.SwapPlatformFee,
                ShippingFee = dto.ShippingFee,
                PriceDifferenceDirection = dto.PriceDifferenceDirection,
                CashTopUp = dto.CashTopUp,
                TotalAmountToPay = dto.TotalAmountToPay,
                TotalAmountToReceive = dto.TotalAmountToReceive,
                WalletBalance = dto.WalletBalance,
                SavedAddresses = dto.SavedAddresses.Select(a => a.ToEntity()).ToList()
            };
        }

        public static SwapOrderDetailsViewModel ToViewModel(this SwapOrderDetailsDto dto)
        {
            return new SwapOrderDetailsViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                Status = dto.Status,
                CreatedAt = dto.CreatedAt,
                CompletedAt = dto.CompletedAt,
                MyItem = new OrderItem
                {
                    Id = dto.MyItem.Id,
                    ListingId = dto.MyItem.ListingId,
                    TitleSnapshot = dto.MyItem.TitleSnapshot,
                    PriceSnapshot = dto.MyItem.PriceSnapshot
                },
                OtherItem = new OrderItem
                {
                    Id = dto.OtherItem.Id,
                    ListingId = dto.OtherItem.ListingId,
                    TitleSnapshot = dto.OtherItem.TitleSnapshot,
                    PriceSnapshot = dto.OtherItem.PriceSnapshot
                },
                MyItemImagePath = dto.MyItemImagePath,
                OtherItemImagePath = dto.OtherItemImagePath,
                OtherUserName = dto.OtherUserName,
                OtherUserGovernorate = dto.OtherUserGovernorate,
                OtherUserRating = dto.OtherUserRating,
                MyConfirmed = dto.MyConfirmed,
                OtherPartyConfirmed = dto.OtherPartyConfirmed,
                MyReceiptConfirmed = dto.MyReceiptConfirmed,
                OtherReceiptConfirmed = dto.OtherReceiptConfirmed,
                CourierName = dto.CourierName,
                TrackingNumber = dto.TrackingNumber,
                ShippedAt = dto.ShippedAt,
                DeliveredAt = dto.DeliveredAt,
                StatusHistories = dto.StatusHistories.Select(h => h.ToEntity()).ToList(),
                HasReviewed = dto.HasReviewed
            };
        }

        public static SwapWorkspaceViewModel ToWorkspaceViewModel(this SwapProposalDetailsDto dto)
        {
            var isOwner = dto.MyRole == DAL.Models.Enums.PartyRole.Owner;
            var stage = dto.Status == DAL.Models.Enums.ProposalStatus.Pending
                ? SwapWorkspaceStage.ProposalPending
                : SwapWorkspaceStage.ProposalClosed;

            decimal signedCashTopUp = 0m;
            if (dto.CashTopUp > 0m)
            {
                if (dto.PriceDifferenceDirection == DAL.Models.Enums.PriceDifferenceDirection.OwnerPays)
                {
                    signedCashTopUp = isOwner ? dto.CashTopUp : -dto.CashTopUp;
                }
                else if (dto.PriceDifferenceDirection == DAL.Models.Enums.PriceDifferenceDirection.OwnerReceives)
                {
                    signedCashTopUp = isOwner ? -dto.CashTopUp : dto.CashTopUp;
                }
            }

            return new SwapWorkspaceViewModel
            {
                Stage = stage,
                ProposalId = dto.ProposalId,
                OrderId = dto.OrderId,
                MyRole = dto.MyRole,
                ProposalStatus = dto.Status,
                ProposalMessage = dto.Message,
                ResponseReason = dto.ResponseReason,
                CreatedAt = dto.CreatedAt,
                MyItemTitle = isOwner ? dto.TargetTitle : dto.OfferedTitle,
                MyItemImagePath = isOwner ? dto.TargetImagePath : dto.OfferedImagePath,
                MyItemCondition = isOwner ? dto.TargetCondition : dto.OfferedCondition,
                OtherItemTitle = isOwner ? dto.OfferedTitle : dto.TargetTitle,
                OtherItemImagePath = isOwner ? dto.OfferedImagePath : dto.TargetImagePath,
                OtherItemCondition = isOwner ? dto.OfferedCondition : dto.TargetCondition,
                OtherUserName = dto.OtherUserName,
                OtherUserRating = dto.OtherUserRating,
                OtherUserGovernorate = dto.OtherUserGovernorate,
                PriceDifferenceDirection = dto.PriceDifferenceDirection,
                PriceDifferenceAmount = dto.CashTopUp,
                CashTopUp = signedCashTopUp
            };
        }

        public static SwapWorkspaceViewModel ToWorkspaceViewModel(this SwapOrderDetailsDto dto)
        {
            var stage = dto.Status switch
            {
                DAL.Models.Enums.OrderStatus.AwaitingConfirmation => SwapWorkspaceStage.OrderAwaitingConfirmation,
                DAL.Models.Enums.OrderStatus.Confirmed => SwapWorkspaceStage.OrderConfirmed,
                DAL.Models.Enums.OrderStatus.Shipped => SwapWorkspaceStage.OrderShipped,
                DAL.Models.Enums.OrderStatus.Delivered => SwapWorkspaceStage.OrderDelivered,
                DAL.Models.Enums.OrderStatus.Completed => SwapWorkspaceStage.OrderCompleted,
                DAL.Models.Enums.OrderStatus.Cancelled => SwapWorkspaceStage.OrderCancelled,
                _ => SwapWorkspaceStage.OrderAwaitingConfirmation
            };

            var addresses = dto.SavedAddresses.Select(a => a.ToEntity()).ToList();
            var defaultAddr = addresses.FirstOrDefault(a => a.IsDefault) ?? addresses.FirstOrDefault();

            return new SwapWorkspaceViewModel
            {
                Stage = stage,
                ProposalId = dto.ProposalId,
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                MyRole = dto.MyRole,
                OrderStatus = dto.Status,
                PaymentMethod = dto.PaymentMethod,
                PaymentStatus = dto.PaymentStatus,
                CancelReason = dto.CancelReason,
                CreatedAt = dto.CreatedAt,
                CompletedAt = dto.CompletedAt,
                MyItemTitle = dto.MyItem.TitleSnapshot,
                MyItemImagePath = dto.MyItemImagePath,
                OtherItemTitle = dto.OtherItem.TitleSnapshot,
                OtherItemImagePath = dto.OtherItemImagePath,
                OtherUserName = dto.OtherUserName,
                OtherUserRating = dto.OtherUserRating,
                OtherUserGovernorate = dto.OtherUserGovernorate,
                PriceDifferenceDirection = dto.PriceDifferenceDirection,
                PriceDifferenceAmount = Math.Abs(dto.CashTopUp),
                SwapPlatformFee = dto.SwapPlatformFee,
                CashTopUp = dto.CashTopUp,
                TotalAmountToPay = dto.TotalAmountToPay,
                TotalAmountToReceive = dto.TotalAmountToReceive,
                WalletBalance = dto.WalletBalance,
                WalletPaidAmount = dto.WalletPaidAmount,
                WalletCreditedAmount = dto.WalletCreditedAmount,
                WalletRefundedAmount = dto.WalletRefundedAmount,
                MyConfirmed = dto.MyConfirmed,
                OtherPartyConfirmed = dto.OtherPartyConfirmed,
                MyReceiptConfirmed = dto.MyReceiptConfirmed,
                OtherReceiptConfirmed = dto.OtherReceiptConfirmed,
                CourierName = dto.CourierName,
                TrackingNumber = dto.TrackingNumber,
                ShippedAt = dto.ShippedAt,
                DeliveredAt = dto.DeliveredAt,
                StatusHistories = dto.StatusHistories.Select(h => h.ToEntity()).ToList(),
                HasReviewed = dto.HasReviewed,
                SavedAddresses = addresses,
                SelectedAddressId = defaultAddr?.Id ?? System.Guid.Empty
            };
        }

        public static ReviewFormViewModel ToViewModel(this SwapIt.BLL.DTOs.Trust.ReviewContextDto dto)
        {
            return new ReviewFormViewModel
            {
                OrderId = dto.OrderId,
                OrderNumber = dto.OrderNumber,
                ItemTitle = dto.ItemTitle,
                CoverImagePath = dto.CoverImagePath,
                ReviewedUserId = dto.ReviewedUserId,
                ReviewedUserName = dto.ReviewedUserName,
                Rating = 5
            };
        }
    }
}
