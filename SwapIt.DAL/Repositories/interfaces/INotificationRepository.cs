using SwapIt.DAL.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    public interface INotificationRepository : IGenericRepository<Notification>
    {
        // IDOR protected
        Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetUserNotificationsPagedAsync(Guid userId, int page, int pageSize, CancellationToken ct = default);
        Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default);
        Task<Notification?> GetByIdAndUserAsync(Guid notificationId, Guid userId, bool track = false, CancellationToken ct = default);
        Task MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default);
        Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default);
        Task<IReadOnlyList<Notification>> GetRecentUnreadAsync(Guid userId, int take = 5, CancellationToken ct = default);
    }
}
