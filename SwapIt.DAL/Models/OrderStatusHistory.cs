using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    public class OrderStatusHistory
    {
        public Guid Id { get; set; }
        public OrderStatus? FromStatus { get; set; }
        public OrderStatus ToStatus { get; set; }
        public string? Note { get; set; }
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

        // Navigations
        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        public Guid ChangedByUserId { get; set; }
        public ApplicationUser? ChangedByUser { get; set; }
    }
}
