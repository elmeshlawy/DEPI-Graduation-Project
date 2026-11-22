using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    [Authorize]
    public class NotificationsController : BaseController
    {
        private readonly INotificationService _notificationService;
        private readonly ILogger<NotificationsController> _logger;

        public NotificationsController(
            INotificationService notificationService,
            ILogger<NotificationsController> logger)
        {
            _notificationService = notificationService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
        {
            const int pageSize = 15;
            var pagedResult = await _notificationService.GetPagedAsync(CurrentUserId, page, pageSize, ct);
            var unreadResult = await _notificationService.GetUnreadCountAsync(CurrentUserId, ct);

            if (!pagedResult.IsSuccess)
            {
                HandleFailure(pagedResult);
                return View(new NotificationsIndexViewModel());
            }

            var vm = new NotificationsIndexViewModel
            {
                Notifications = pagedResult.Value.Items.Select(x => x.ToEntity()).ToList(),
                UnreadCount = unreadResult.IsSuccess ? unreadResult.Value : 0,
                Pagination = new PaginationViewModel
                {
                    CurrentPage = pagedResult.Value.CurrentPage,
                    TotalPages = pagedResult.Value.TotalPages,
                    TotalItems = pagedResult.Value.TotalItems,
                    PageSize = pagedResult.Value.PageSize
                }
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _notificationService.MarkReadAsync(id, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllAsRead(CancellationToken ct = default)
        {
            var result = await _notificationService.MarkAllReadAsync(CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = "All notifications marked as read.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
