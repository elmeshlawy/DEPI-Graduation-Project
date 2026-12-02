using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Repository contract for user notifications (BR-06, BR-07, BR-11, BR-13).
    /// All methods require userId to guarantee IDOR isolation: users can never view or update others' alerts.
    /// </summary>
    public interface INotificationRepository : IGenericRepository<Notification>
    {
        /// <summary>Retrieves paginated notifications for the specified user, newest first (IDOR protected).</summary>
        Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetUserNotificationsPagedAsync(Guid userId, int page, int pageSize, CancellationToken ct = default);
        /// <summary>Counts unread notifications for navbar bell icon badge display.</summary>
        Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default);
        /// <summary>Retrieves a notification only if it belongs to the given user; prevents IDOR access.</summary>
        Task<Notification?> GetByIdAndUserAsync(Guid notificationId, Guid userId, bool track = false, CancellationToken ct = default);
        /// <summary>Marks a specific notification as read after confirming user ownership.</summary>
        Task MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default);
        /// <summary>Marks all notifications for the user as read in bulk.</summary>
        Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default);
        /// <summary>Retrieves up to take recent unread notifications for quick dropdown preview.</summary>
        Task<IReadOnlyList<Notification>> GetRecentUnreadAsync(Guid userId, int take = 5, CancellationToken ct = default);
    }
}
