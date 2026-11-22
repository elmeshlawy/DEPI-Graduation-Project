using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Notification;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface INotificationService
    {
        /// <summary>
        /// Adds a notification entity to the current Unit of Work.
        /// NOTE: Does NOT call SaveChangesAsync; this allows notifications to commit atomically with the outer business operation.
        /// </summary>
        void Create(
            Guid userId,
            NotificationType type,
            string title,
            string message,
            string? link = null,
            Guid? relatedEntityId = null,
            string? relatedEntityType = null);

        /// <summary>
        /// Adds notifications for multiple users to the current Unit of Work.
        /// NOTE: Does NOT call SaveChangesAsync; commits atomically with the outer business operation.
        /// </summary>
        void CreateForMany(
            IEnumerable<Guid> userIds,
            NotificationType type,
            string title,
            string message,
            string? link = null,
            Guid? relatedEntityId = null,
            string? relatedEntityType = null);

        Task<Result<int>> GetUnreadCountAsync(Guid userId, CancellationToken ct = default);

        Task<Result<IReadOnlyList<NotificationDto>>> GetRecentAsync(Guid userId, int take = 5, CancellationToken ct = default);

        Task<Result<PagedResult<NotificationDto>>> GetPagedAsync(Guid userId, int page = 1, int pageSize = 10, CancellationToken ct = default);

        Task<Result> MarkReadAsync(Guid id, Guid userId, CancellationToken ct = default);

        Task<Result> MarkAllReadAsync(Guid userId, CancellationToken ct = default);
    }
}
