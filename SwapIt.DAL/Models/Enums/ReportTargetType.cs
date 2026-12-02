using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Identifies the entity domain being reported for policy violation.
    /// Used by reporting services and admin moderation panels.
    /// </summary>
    public enum ReportTargetType
    {
        /// <summary>Item listing violating community rules (e.g. prohibited goods, misleading photos).</summary>
        Listing=1,
        /// <summary>User account displaying abusive behavior, fraud, or spam.</summary>
        User=2,
        /// <summary>Order disputed due to non-delivery, damaged goods, or trade fraud.</summary>
        Order=3
    }
}
