using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Distinguishes between direct sale orders and barter swap orders.
    /// Used by fee calculators, order services, and fulfillment coordinators to route business logic.
    /// </summary>
    public enum OrderType
    {
        /// <summary>Direct purchase transaction with buyer payment and seller payout (BR-02, BR-09).</summary>
        Sale = 1,
        /// <summary>Barter exchange transaction between two users with flat fees and optional cash top-up (BR-10).</summary>
        Swap = 2,
        /// <summary>Internal discriminator value representing dual-capable listings or general queries.</summary>
        Both = 3
    }
   
    
}


