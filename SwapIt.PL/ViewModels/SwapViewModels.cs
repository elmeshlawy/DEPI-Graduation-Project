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
        public decimal TargetCashTopUpRequested { get; set; }
        public string TargetOwnerName { get; set; } = string.Empty;
        public decimal TargetOwnerRating { get; set; } = 5.0m;
        public bool TargetAcceptAnyCategory { get; set; } = true;
        public List<Guid> TargetAcceptedCategoryIds { get; set; } = new List<Guid>();

        [Required(ErrorMessage = "Please select one of your active items to offer in this swap.")]
        [Display(Name = "Select Your Item to Offer")]
        public Guid SelectedOfferedListingId { get; set; }

        [Display(Name = "Optional Cash Top-Up (EGP)")]
        public decimal CashTopUpOffered { get; set; } = 0;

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
        public decimal ShippingFee { get; set; } = 50.0m;
        public decimal CashTopUp { get; set; } // Positive if I pay, negative if I receive
        public decimal TotalAmountToPay { get; set; }
        public decimal TotalAmountToReceive { get; set; }

        [Required(ErrorMessage = "Please select a shipping/delivery address.")]
        [Display(Name = "Delivery Address")]
        public Guid SelectedAddressId { get; set; }

        public IEnumerable<Address> SavedAddresses { get; set; } = new List<Address>();

        [Required(ErrorMessage = "Please choose a payment method.")]
        [Display(Name = "Payment Method for Fees")]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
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
}
