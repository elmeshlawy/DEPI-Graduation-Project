using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Categorizes user-facing notifications for real-time alerts and user inbox entries.
    /// Used by NotificationService and UI badge components to build contextual links and messages.
    /// </summary>
    public enum NotificationType
    {
        /// <summary>Informs a listing owner that a new swap offer was submitted for their item (BR-06).</summary>
        ProposalReceived=1, 
        /// <summary>Informs a swap proposer that their offer was accepted by the owner (BR-07).</summary>
        ProposalAccepted=2, 
        /// <summary>Informs a swap proposer that their offer was rejected by the owner.</summary>
        ProposalRejected=3,
        /// <summary>Informs the owner that the proposer withdrew their pending swap offer.</summary>
        ProposalCancelled=4,
        /// <summary>Informs a proposer that their offer was auto-closed because one of the items was traded elsewhere (BR-07).</summary>
        ProposalClosed=5,
        /// <summary>Informs a seller that an item was purchased via Buy Now (BR-04).</summary>
        OrderPlaced=6,
        /// <summary>Informs the buyer/swapper that the counterparty or system confirmed order processing.</summary>
        OrderConfirmed=7,
        /// <summary>Informs the recipient that their package has been dispatched by courier.</summary>
        OrderShipped=8, 
        /// <summary>Informs the recipient that their shipment arrived at the delivery address.</summary>
        OrderDelivered=9,
        /// <summary>Informs both parties that the transaction reached its final successful state (BR-11).</summary>
        OrderCompleted=10,
        /// <summary>Informs the involved parties that the order was cancelled, with reason provided (BR-13).</summary>
        OrderCancelled=11,
        /// <summary>Generic order progress change notification when an intermediary step updates.</summary>
        OrderStatusChanged=12,
        /// <summary>Alerts a listing owner that their item was deactivated or unlisted.</summary>
        ListingDeactivated=13,
        /// <summary>Alerts a user that a counterparty posted a review and rating for a completed order.</summary>
        ReviewReceived=14,
        /// <summary>Informs a swap party that the counterparty confirmed their shipping address/details.</summary>
        SwapDetailsConfirmed=15

        

    }
}
