using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System.Linq;
using System.Threading.Tasks;

namespace SwapIt.PL.ViewComponents
{
    public class NotificationBellViewComponent : ViewComponent
    {
        private readonly INotificationService _notificationService;

        public NotificationBellViewComponent(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (UserClaimsPrincipal?.Identity?.IsAuthenticated != true)
            {
                return Content(string.Empty);
            }

            var userId = UserClaimsPrincipal.GetUserId();
            var unreadRes = await _notificationService.GetUnreadCountAsync(userId);
            var recentRes = await _notificationService.GetRecentAsync(userId, 5);

            var notifications = (recentRes.Data ?? Enumerable.Empty<BLL.DTOs.Notification.NotificationDto>())
                .Select(d => new Notification
                {
                    Id = d.Id,
                    Type = d.Type,
                    Title = d.Title,
                    Message = d.Message,
                    CreatedAt = d.CreatedAt,
                    IsRead = d.IsRead,
                    RelatedEntityType = d.RelatedEntityType,
                    RelatedEntityId = d.RelatedEntityId,
                    UserId = userId
                }).ToList();

            var model = new NotificationBellViewModel
            {
                UnreadCount = unreadRes.Data,
                RecentNotifications = notifications
            };

            return View("~/Views/Shared/_NotificationBell.cshtml", model);
        }
    }
}
