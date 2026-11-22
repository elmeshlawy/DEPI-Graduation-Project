using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    public enum NotificationType
    {
        ProposalReceived=1, 
        ProposalAccepted=2, 
        ProposalRejected=3,
        ProposalCancelled=4,
        ProposalClosed=5,
        OrderPlaced=6,
        OrderConfirmed=7,
        OrderShipped=8, 
        OrderDelivered=9,
        OrderCompleted=10,
        OrderCancelled=11,
        OrderStatusChanged=12,
        ListingDeactivated=13,
        ReviewReceived=14,
        SwapDetailsConfirmed=15

        

    }
}
