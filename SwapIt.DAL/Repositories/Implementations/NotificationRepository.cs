using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    public class NotificationRepository : GenericRepository<Notification>, INotificationRepository
    {
        public NotificationRepository(AppDbContext context) : base(context) { }

        public async Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetUserNotificationsPagedAsync(Guid userId, int page, int pageSize, CancellationToken ct = default)
        {
            // IDOR Protection: strictly by userId
            var q = _set.AsNoTracking().Where(n => n.UserId == userId);

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(n => n.CreatedAt)
                               .Skip((Math.Max(1, page) - 1) * pageSize)
                               .Take(pageSize)
                               .ToListAsync(ct);

            return (items, total);
        }

        public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .CountAsync(n => n.UserId == userId && !n.IsRead, ct);
        }

        public async Task<Notification?> GetByIdAndUserAsync(Guid notificationId, Guid userId, bool track = false, CancellationToken ct = default)
        {
            var q = track ? _set : _set.AsNoTracking();
            return await q.FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, ct);
        }

        public async Task MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default)
        {
            var notification = await _set.FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, ct);
            if (notification != null && !notification.IsRead)
            {
                notification.IsRead = true;
            }
        }

        public async Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default)
        {
            var unread = await _set.Where(n => n.UserId == userId && !n.IsRead).ToListAsync(ct);
            foreach (var n in unread)
            {
                n.IsRead = true;
            }
        }

        public async Task<IReadOnlyList<Notification>> GetRecentUnreadAsync(Guid userId, int take = 5, CancellationToken ct = default)
        {
            return await _set.AsNoTracking()
                             .Where(n => n.UserId == userId)
                             .OrderByDescending(n => n.CreatedAt)
                             .Take(take)
                             .ToListAsync(ct);
        }
    }
}
