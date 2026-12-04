using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;

namespace SwapIt.PL.ViewModels
{
    public class SelectableSwapListingViewModel
    {
        public Listing Listing { get; set; } = new Listing();
        public bool IsEligible { get; set; } = true;
        public string? IneligibleReason { get; set; }
    }

    public class ProposeSwapViewModel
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

        [Required(ErrorMessage = "Please select one of your active items to offer in this swap.")]
        [Display(Name = "Select Your Item to Offer")]
        public Guid SelectedOfferedListingId { get; set; }

        [Display(Name = "Price Difference Direction")]
        public PriceDifferenceDirection PriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;

        [Display(Name = "Price Difference Amount (EGP)")]
        public decimal? CashTopUpOffered { get; set; } = 0;

        [StringLength(500, ErrorMessage = "Proposal message cannot exceed 500 characters.")]
        [Display(Name = "Message to Owner (Optional)")]
        public string? Message { get; set; }

        public List<SelectableSwapListingViewModel> MyActiveListings { get; set; } = new List<SelectableSwapListingViewModel>();
    }

    public class SwapProposalItemViewModel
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

        public bool CanAccept => Status == ProposalStatus.Pending;
        public bool CanReject => Status == ProposalStatus.Pending;
        public bool CanCancel => Status == ProposalStatus.Pending;
    }

    public class SwapProposalsTabsViewModel
    {
        public string ActiveTab { get; set; } = "received";
        public IEnumerable<SwapProposalItemViewModel> ReceivedProposals { get; set; } = new List<SwapProposalItemViewModel>();
        public IEnumerable<SwapProposalItemViewModel> SentProposals { get; set; } = new List<SwapProposalItemViewModel>();
        public int ReceivedCount { get; set; }
        public int SentCount { get; set; }
    }

    public class SwapOrderConfirmViewModel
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

        public decimal SwapPlatformFee { get; set; } = 30.0m;
        public decimal ShippingFee { get; set; } = 0m;
        public PriceDifferenceDirection PriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;
        public decimal CashTopUp { get; set; } // Positive if I pay, negative if I receive
        public decimal TotalAmountToPay { get; set; }
        public decimal TotalAmountToReceive { get; set; }
        public decimal WalletBalance { get; set; }
        public decimal Shortfall => Math.Max(0m, TotalAmountToPay - WalletBalance);
        public bool HasSufficientFunds => WalletBalance >= TotalAmountToPay;

        [Required(ErrorMessage = "Please select a shipping/delivery address.")]
        [Display(Name = "Delivery Address")]
        public Guid SelectedAddressId { get; set; }

        public IEnumerable<Address> SavedAddresses { get; set; } = new List<Address>();

        [Display(Name = "Payment Method")]
        public PaymentMethod? PaymentMethod { get; set; }
    }

    public class SwapOrderDetailsViewModel
    {
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public OrderItem MyItem { get; set; } = new OrderItem();
        public OrderItem OtherItem { get; set; } = new OrderItem();
        public string? MyItemImagePath { get; set; }
        public string? OtherItemImagePath { get; set; }

        public string OtherUserName { get; set; } = string.Empty;
        public string OtherUserGovernorate { get; set; } = string.Empty;
        public decimal OtherUserRating { get; set; } = 5.0m;

        public bool MyConfirmed { get; set; }
        public bool OtherPartyConfirmed { get; set; }

        public bool MyReceiptConfirmed { get; set; }
        public bool OtherReceiptConfirmed { get; set; }

        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }

        public IEnumerable<OrderStatusHistory> StatusHistories { get; set; } = new List<OrderStatusHistory>();

        public bool CanConfirmReceipt => Status == OrderStatus.Delivered && !MyReceiptConfirmed;
        public bool CanCancel => Status == OrderStatus.AwaitingConfirmation || Status == OrderStatus.Confirmed;
        public bool CanReview => Status == OrderStatus.Completed;
        public bool HasReviewed { get; set; }
    }

    public enum SwapWorkspaceStage
    {
        Propose = 0,
        ProposalPending = 1,
        ProposalClosed = 2,
        OrderAwaitingConfirmation = 3,
        OrderConfirmed = 4,
        OrderShipped = 5,
        OrderDelivered = 6,
        OrderCompleted = 7,
        OrderCancelled = 8
    }

    public class SwapWorkspaceViewModel
    {
        public SwapWorkspaceStage Stage { get; set; }
        public Guid? ProposalId { get; set; }
        public Guid? OrderId { get; set; }
        public string? OrderNumber { get; set; }
        public PartyRole MyRole { get; set; } = PartyRole.Proposer;

        public ProposalStatus? ProposalStatus { get; set; }
        public OrderStatus? OrderStatus { get; set; }
        public PaymentMethod? PaymentMethod { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }

        public string? ProposalMessage { get; set; }
        public string? ResponseReason { get; set; }
        public string? CancelReason { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public string MyItemTitle { get; set; } = string.Empty;
        public string? MyItemImagePath { get; set; }
        public ItemCondition? MyItemCondition { get; set; }

        public string OtherItemTitle { get; set; } = string.Empty;
        public string? OtherItemImagePath { get; set; }
        public ItemCondition? OtherItemCondition { get; set; }

        public string OtherUserName { get; set; } = string.Empty;
        public decimal OtherUserRating { get; set; } = 5.0m;
        public string OtherUserGovernorate { get; set; } = string.Empty;

        public PriceDifferenceDirection PriceDifferenceDirection { get; set; } = PriceDifferenceDirection.None;
        public decimal PriceDifferenceAmount { get; set; }
        public decimal SwapPlatformFee { get; set; }
        public decimal CashTopUp { get; set; } // Positive if I pay, negative if I receive
        public decimal TotalAmountToPay { get; set; }
        public decimal TotalAmountToReceive { get; set; }
        public decimal WalletBalance { get; set; }
        public decimal Shortfall => Math.Max(0m, TotalAmountToPay - WalletBalance);
        public bool HasSufficientFunds => WalletBalance >= TotalAmountToPay;

        public decimal WalletPaidAmount { get; set; }
        public decimal WalletCreditedAmount { get; set; }
        public decimal WalletRefundedAmount { get; set; }

        public bool MyConfirmed { get; set; }
        public bool OtherPartyConfirmed { get; set; }
        public bool MyReceiptConfirmed { get; set; }
        public bool OtherReceiptConfirmed { get; set; }

        public string? CourierName { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }

        public IEnumerable<OrderStatusHistory> StatusHistories { get; set; } = new List<OrderStatusHistory>();
        public bool HasReviewed { get; set; }

        [Display(Name = "Delivery Address")]
        public Guid SelectedAddressId { get; set; }
        public IEnumerable<Address> SavedAddresses { get; set; } = new List<Address>();

        public string TopUpIdempotencyKey { get; set; } = Guid.NewGuid().ToString("N");
        public IReadOnlyList<SwapIt.BLL.Rules.TestCardOption> TestCards => SwapIt.BLL.Rules.TestCardCatalog.All;

        public ProposeSwapViewModel? ProposeForm { get; set; }

        public bool CanAcceptOrRejectProposal => Stage == SwapWorkspaceStage.ProposalPending && MyRole == PartyRole.Owner;
        public bool CanCancelProposal => Stage == SwapWorkspaceStage.ProposalPending && MyRole == PartyRole.Proposer;
        public bool CanPayAndConfirm => Stage == SwapWorkspaceStage.OrderAwaitingConfirmation && !MyConfirmed;
        public bool CanConfirmReceipt => Stage == SwapWorkspaceStage.OrderDelivered && !MyReceiptConfirmed;
        public bool CanRecordLateReceipt => Stage == SwapWorkspaceStage.OrderCompleted && !MyReceiptConfirmed;
        public bool CanCancelOrder => Stage is SwapWorkspaceStage.OrderAwaitingConfirmation or SwapWorkspaceStage.OrderConfirmed;
        public bool CanReview => Stage == SwapWorkspaceStage.OrderCompleted;
    }
}
