using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Supported payment channels for settling orders and platform fees.
    /// Used during order checkout and payment status resolution.
    /// </summary>
    public enum PaymentMethod
    {
        /// <summary>Cash payment collected upon delivery by courier (legacy/swaps).</summary>
        CashOnDelivery = 1,
        /// <summary>Simulated instant digital payment (historical orders).</summary>
        OnlineSimulated = 2,
        /// <summary>Payment settled using the user's SwapIt wallet balance.</summary>
        Wallet = 3
    }
}
