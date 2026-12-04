using SwapIt.BLL.DTOs.Address;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.DTOs.Order;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;

namespace SwapIt.BLL.DTOs.Swap
{
    public class SelectableSwapListingDto
    {
        public ListingCardDto Listing { get; set; } = new ListingCardDto();
        public bool IsEligible { get; set; } = true;
        public string? IneligibleReason { get; set; }
    }

    public class ProposeSwapContextDto
    {
        public Guid TargetListingId { get; set; }
        public string TargetListingTitle { get; set; } = string.Empty;
        public string? TargetListingImagePath { get; set; }
        public ItemCondition TargetCondition { get; set; }
        public string TargetGovernorate { get; set; } = string.Empty;
        public string? TargetWantedDescription { get; set; }
        public PriceDifferenceDirection TargetPriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;
        public decimal TargetCashTopUpRequested { get; set; }
        public string TargetOwnerName { get; set; } = string.Empty;
        public decimal TargetOwnerRating { get; set; } = 5.0m;
        public bool TargetAcceptAnyCategory { get; set; } = true;
        public List<Guid> TargetAcceptedCategoryIds { get; set; } = new List<Guid>();
        public List<string> TargetAcceptedCategoryNames { get; set; } = new List<string>();

        public List<SelectableSwapListingDto> MyActiveListings { get; set; } = new List<SelectableSwapListingDto>();
    }

    public class SubmitSwapProposalDto
    {
        public Guid TargetListingId { get; set; }
        public Guid OfferedListingId { get; set; }
        public PriceDifferenceDirection? PriceDifferenceDirection { get; set; }
        public decimal CashTopUpOffered { get; set; } = 0;
        public string? Message { get; set; }
    }

    public class SwapProposalItemDto
    {
        public Guid ProposalId { get; set; }
        public ProposalStatus Status { get; set; }
        public string? Message { get; set; }
        public PriceDifferenceDirection PriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;
        public decimal CashTopUp { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? RespondedAt { get; set; }
        public string? ResponseReason { get; set; }

        public Guid OfferedListingId { get; set; }
        public string OfferedTitle { get; set; } = string.Empty;
        public string? OfferedImagePath { get; set; }
        public ItemCondition OfferedCondition { get; set; }

        public Guid TargetListingId { get; set; }
        public string TargetTitle { get; set; } = string.Empty;
        public string? TargetImagePath { get; set; }

        public string OtherUserName { get; set; } = string.Empty;
        public decimal OtherUserRating { get; set; } = 5.0m;
        public string OtherUserGovernorate { get; set; } = string.Empty;
    }

    public class SwapProposalsSummaryDto
    {
        public IReadOnlyList<SwapProposalItemDto> ReceivedProposals { get; set; } = new List<SwapProposalItemDto>();
        public IReadOnlyList<SwapProposalItemDto> SentProposals { get; set; } = new List<SwapProposalItemDto>();
        public int ReceivedCount { get; set; }
        public int SentCount { get; set; }
    }

    public class SwapOrderConfirmContextDto
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public PartyRole MyRole { get; set; }

        public string MyItemTitle { get; set; } = string.Empty;
        public string? MyItemImagePath { get; set; }

        public string OtherItemTitle { get; set; } = string.Empty;
        public string? OtherItemImagePath { get; set; }

        public string OtherUserName { get; set; } = string.Empty;
        public decimal OtherUserRating { get; set; } = 5.0m;

        public bool MyConfirmed { get; set; }
        public bool OtherPartyConfirmed { get; set; }

        public decimal SwapPlatformFee { get; set; }
        public decimal ShippingFee { get; set; } // 0 for swaps (included in platform fee)
        public PriceDifferenceDirection PriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;
        public decimal CashTopUp { get; set; }
        public decimal TotalAmountToPay { get; set; }
        public decimal TotalAmountToReceive { get; set; }
        public decimal WalletBalance { get; set; }
        public decimal Shortfall => Math.Max(0m, TotalAmountToPay - WalletBalance);
        public bool HasSufficientFunds => WalletBalance >= TotalAmountToPay;

        public IReadOnlyList<AddressDto> SavedAddresses { get; set; } = new List<AddressDto>();
    }

    public class ConfirmSwapOrderDto
    {
        public Guid OrderId { get; set; }
        public Guid DeliveryAddressId { get; set; }
        public PaymentMethod? PaymentMethod { get; set; }
    }

    public class SwapOrderItemDto
    {
        public Guid Id { get; set; }
        public Guid ListingId { get; set; }
        public string TitleSnapshot { get; set; } = string.Empty;
        public decimal? PriceSnapshot { get; set; }
        public string? ImagePath { get; set; }
        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
    }

    public class SwapProposalDetailsDto
    {
        public Guid ProposalId { get; set; }
        public Guid? OrderId { get; set; }
        public ProposalStatus Status { get; set; }
        public PartyRole MyRole { get; set; }
        public string? Message { get; set; }
        public string? ResponseReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? RespondedAt { get; set; }

        public Guid TargetListingId { get; set; }
        public string TargetTitle { get; set; } = string.Empty;
        public string? TargetImagePath { get; set; }
        public ItemCondition TargetCondition { get; set; }
        public string TargetGovernorate { get; set; } = string.Empty;

        public Guid OfferedListingId { get; set; }
        public string OfferedTitle { get; set; } = string.Empty;
        public string? OfferedImagePath { get; set; }
        public ItemCondition OfferedCondition { get; set; }
        public string OfferedGovernorate { get; set; } = string.Empty;

        public PriceDifferenceDirection PriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;
        public decimal CashTopUp { get; set; }

        public string OtherUserName { get; set; } = string.Empty;
        public decimal OtherUserRating { get; set; } = 5.0m;
        public string OtherUserGovernorate { get; set; } = string.Empty;
    }

    public class SwapOrderDetailsDto
    {
        public Guid OrderId { get; set; }
        public Guid? ProposalId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }
        public PartyRole MyRole { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public string? CancelReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public SwapOrderItemDto MyItem { get; set; } = new SwapOrderItemDto();
        public SwapOrderItemDto OtherItem { get; set; } = new SwapOrderItemDto();
        public string? MyItemImagePath { get; set; }
        public string? OtherItemImagePath { get; set; }

        public string OtherUserName { get; set; } = string.Empty;
        public string OtherUserGovernorate { get; set; } = string.Empty;
        public decimal OtherUserRating { get; set; } = 5.0m;

        public bool MyConfirmed { get; set; }
        public bool OtherPartyConfirmed { get; set; }

        public bool MyReceiptConfirmed { get; set; }
        public bool OtherReceiptConfirmed { get; set; }

        public decimal SwapPlatformFee { get; set; }
        public PriceDifferenceDirection PriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;
        public decimal CashTopUp { get; set; }
        public decimal TotalAmountToPay { get; set; }
        public decimal TotalAmountToReceive { get; set; }
        public decimal WalletBalance { get; set; }
        public decimal Shortfall => Math.Max(0m, TotalAmountToPay - WalletBalance);
        public bool HasSufficientFunds => WalletBalance >= TotalAmountToPay;
        public decimal WalletPaidAmount { get; set; }
        public decimal WalletCreditedAmount { get; set; }
        public decimal WalletRefundedAmount { get; set; }
        public IReadOnlyList<AddressDto> SavedAddresses { get; set; } = new List<AddressDto>();

        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }

        public IReadOnlyList<OrderStatusHistoryDto> StatusHistories { get; set; } = new List<OrderStatusHistoryDto>();
        public bool HasReviewed { get; set; }
    }
}
