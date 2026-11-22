using System.Collections.Generic;
using SwapIt.DAL.Models;

namespace SwapIt.PL.ViewModels
{
    public class NotificationsIndexViewModel
    {
        public IEnumerable<Notification> Notifications { get; set; } = new List<Notification>();
        public int UnreadCount { get; set; }
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }

    public class NotificationBellViewModel
    {
        public int UnreadCount { get; set; }
        public IEnumerable<Notification> RecentNotifications { get; set; } = new List<Notification>();
    }
}
