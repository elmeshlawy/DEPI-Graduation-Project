using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Notification;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public NotificationService(IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public void Create(
            Guid userId,
            NotificationType type,
            string title,
            string message,
            string? link = null,
            Guid? relatedEntityId = null,
            string? relatedEntityType = null)
        {
            var notification = new Notification
            {
                UserId = userId,
                Type = type,
                Title = title.Length > 100 ? title[..100] : title,
                Message = message.Length > 300 ? message[..300] : message,
                RelatedEntityId = relatedEntityId,
                RelatedEntityType = relatedEntityType,
                IsRead = false,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };

            _unitOfWork.Notifications.Add(notification);
        }

        public void CreateForMany(
            IEnumerable<Guid> userIds,
            NotificationType type,
            string title,
            string message,
            string? link = null,
            Guid? relatedEntityId = null,
            string? relatedEntityType = null)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var safeTitle = title.Length > 100 ? title[..100] : title;
            var safeMessage = message.Length > 300 ? message[..300] : message;

            foreach (var userId in userIds)
            {
                var notification = new Notification
                {
                    UserId = userId,
                    Type = type,
                    Title = safeTitle,
                    Message = safeMessage,
                    RelatedEntityId = relatedEntityId,
                    RelatedEntityType = relatedEntityType,
                    IsRead = false,
                    CreatedAt = now
                };

                _unitOfWork.Notifications.Add(notification);
            }
        }

        public async Task<Result<int>> GetUnreadCountAsync(Guid userId, CancellationToken ct = default)
        {
            var count = await _unitOfWork.Notifications.GetUnreadCountAsync(userId, ct);
            return Result<int>.Ok(count);
        }

        public async Task<Result<IReadOnlyList<NotificationDto>>> GetRecentAsync(Guid userId, int take = 5, CancellationToken ct = default)
        {
            var items = await _unitOfWork.Notifications.GetRecentUnreadAsync(userId, take, ct);
            var dtos = items.Select(MapToDto).ToList();
            return Result<IReadOnlyList<NotificationDto>>.Ok(dtos);
        }

        public async Task<Result<PagedResult<NotificationDto>>> GetPagedAsync(Guid userId, int page = 1, int pageSize = 10, CancellationToken ct = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var (items, totalCount) = await _unitOfWork.Notifications.GetUserNotificationsPagedAsync(userId, page, pageSize, ct);
            var dtos = items.Select(MapToDto).ToList();

            var paged = new PagedResult<NotificationDto>(dtos, totalCount, page, pageSize);
            return Result<PagedResult<NotificationDto>>.Ok(paged);
        }

        public async Task<Result> MarkReadAsync(Guid id, Guid userId, CancellationToken ct = default)
        {
            // IDOR Protection: verifying notification belongs to user
            var notification = await _unitOfWork.Notifications.GetByIdAndUserAsync(id, userId, track: false, ct);
            if (notification == null)
                return Result.Fail(ErrorCode.NotFound, "Notification not found.");

            await _unitOfWork.Notifications.MarkAsReadAsync(id, userId, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result> MarkAllReadAsync(Guid userId, CancellationToken ct = default)
        {
            await _unitOfWork.Notifications.MarkAllAsReadAsync(userId, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return Result.Ok();
        }

        private static NotificationDto MapToDto(Notification n) => new()
        {
            Id = n.Id,
            Type = n.Type,
            Title = n.Title,
            Message = n.Message,
            IsRead = n.IsRead,
            RelatedEntityType = n.RelatedEntityType,
            RelatedEntityId = n.RelatedEntityId,
            CreatedAt = n.CreatedAt
        };
    }
}
