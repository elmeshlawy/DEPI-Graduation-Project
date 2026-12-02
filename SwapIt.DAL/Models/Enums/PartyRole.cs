using System;
using System.Collections.Generic;
using System.Text;

namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Identifies the role of a participant associated with an order (OrderParty entity).
    /// Used for authorization checks, privacy filters, and financial accounting.
    /// </summary>
    public enum PartyRole
    {
        /// <summary>The purchasing user paying item price and shipping in a sale order (BR-09).</summary>
        Buyer = 1,
        /// <summary>The owner receiving payout minus platform commission in a sale order (BR-09).</summary>
        Seller = 2,
        /// <summary>The owner of the original target listing in a swap order trade.</summary>
        Owner =3,
        /// <summary>The user who offered their item and initiated the swap proposal (BR-06, BR-10).</summary>
        Proposer = 4
    }
}
