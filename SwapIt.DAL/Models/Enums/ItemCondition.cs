using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Represents the physical and operational condition of a listed item.
    /// Used by buyers and swappers to assess item quality before transacting.
    /// </summary>
    public enum ItemCondition
    {
        /// <summary>Brand new, never used, in original packaging.</summary>
       New = 1,
        /// <summary>Pre-owned but with no visible wear and fully functional.</summary>
        LikeNew = 2,
        /// <summary>Minor cosmetic wear from regular use, fully functional.</summary>
        Good = 3,
        /// <summary>Visible wear or minor blemishes, but still functions as intended.</summary>
        Fair = 4,
        /// <summary>Heavy signs of use or cosmetic damage, suitable for repairs or parts.</summary>
        Poor = 5
    }
}
