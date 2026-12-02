using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Specifies the transaction mode(s) supported by a listing (BR-01).
    /// Used by proposal validators, checkout services, and catalog filtering.
    /// </summary>
    public enum ListingType
    {
        /// <summary>Available for direct purchase only; requires a fixed positive price (BR-01).</summary>
        Sale = 1,
        /// <summary>Available for item-for-item trade proposals only; price is zero/not applicable (BR-01).</summary>
        Swap = 2,
        /// <summary>Allows both direct purchase and swap proposals; requires price > 0 (BR-01).</summary>
        Both = 3,
       
    }
}
