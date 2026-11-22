using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Models
{
    public class Notification
    {
        public Guid Id { get; set; }
        public NotificationType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; } = false;
        public string? RelatedEntityType { get; set; }
        public Guid? RelatedEntityId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigations
        public Guid UserId { get; set; }
        public ApplicationUser? User { get; set; }
    }
}
