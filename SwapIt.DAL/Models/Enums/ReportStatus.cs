using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Lifecycle status of a moderation report filed against a user, listing, or order.
    /// Used by admin moderation queues to track investigation and action.
    /// </summary>
    public enum ReportStatus
    {
        /// <summary>Newly submitted report awaiting administrative review.</summary>
        Open=1,
        /// <summary>Moderator inspected report and took disciplinary or resolving action.</summary>
        Reviewed=2,
        /// <summary>Moderator investigated report and found no policy violation.</summary>
        Dismissed=3
        
    }
}
