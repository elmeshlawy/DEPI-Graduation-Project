namespace SwapIt.DAL.Models.Enums
{
    /// <summary>
    /// Represents the finite states in the unified order lifecycle state machine (BR-11).
    /// Used by OrderLifecycleService and OrderStateMachine to enforce valid transitions.
    /// Completed and Cancelled represent terminal states from which no further transitions can occur.
    /// </summary>
    public enum OrderStatus
    {
        /// <summary>Initial state for a newly placed sale order awaiting confirmation (BR-04).</summary>
        Pending = 1,
        /// <summary>State for a newly accepted swap order awaiting both parties to confirm delivery details.</summary>
        AwaitingConfirmation = 2,
        /// <summary>Both parties or seller confirmed; order is prepared for fulfillment and shipping.</summary>
        Confirmed = 3,
        /// <summary>Package is in transit with courier; standard user cancellation is locked (BR-13).</summary>
        Shipped = 4,
        /// <summary>Package arrived at destination; awaiting inspection or auto-completion timeout.</summary>
        Delivered = 5,
        /// <summary>Terminal success state; funds settled, items marked Sold or Swapped (BR-04, BR-11).</summary>
        Completed = 6,
        /// <summary>Terminal cancellation state; items released back to Active, refunds staged (BR-04, BR-11, BR-13).</summary>
        Cancelled = 7
    }
}
