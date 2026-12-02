using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Tracks the lifecycle state of an item listing (BR-03).
    /// Used by listing services, search filters, and order placement workflows.
    /// Only listings in the Active state are public, browsable, and tradable.
    /// </summary>
    public enum ListingStatus
    {
        /// <summary>Publicly browsable and available for purchase or swap proposals (BR-03).</summary>
        Active = 1,
        /// <summary>Locked under an active order or accepted swap; temporarily unavailable to others (BR-04, BR-07).</summary>
        Reserved = 2,
        /// <summary>Permanently completed via a sale transaction; cannot be re-purchased (BR-04).</summary>
        Sold = 3,
        /// <summary>Permanently completed via a successful swap trade (BR-04, BR-07).</summary>
        Swapped = 4,
        /// <summary>Hidden from public view by the owner or administrator; not tradable (BR-03).</summary>
        Inactive = 5
    }
}
