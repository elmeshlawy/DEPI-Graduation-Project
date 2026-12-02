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
       
        /// <summary>Cash payment collected upon delivery by courier.</summary>
        CashOnDelivery = 1,
        /// <summary>Simulated instant digital payment (mock credit card / digital wallet).</summary>
        OnlineSimulated = 2
    }
}
