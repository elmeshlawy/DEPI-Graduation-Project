using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Areas.Admin.Extensions;
using SwapIt.PL.ViewModels;
using SwapIt.PL.ViewModels.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Areas.Admin.Controllers
{
    public class UsersController : AdminBaseController
    {
        private readonly IAdminUserService _adminUserService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(
            IAdminUserService adminUserService,
            ILogger<UsersController> logger)
        {
            _adminUserService = adminUserService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? status = "all", int page = 1, CancellationToken ct = default)
        {
            var normalizedStatus = string.IsNullOrWhiteSpace(status) ? "all" : status.ToLowerInvariant();
            var filterDto = new AdminUsersFilterDto
            {
                Search = search,
                Status = normalizedStatus,
                Page = page < 1 ? 1 : page,
                PageSize = 15
            };

            var result = await _adminUserService.GetUsersAsync(CurrentUserId, filterDto, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(new AdminUsersIndexViewModel
                {
                    Search = search,
                    Status = normalizedStatus,
                    CurrentAdminId = CurrentUserId
                });
            }

            var paged = result.Value;
            var routeValues = new Dictionary<string, string>();
            if (!string.IsNullOrWhiteSpace(search)) routeValues["search"] = search;
            if (!string.IsNullOrWhiteSpace(status) && status != "all") routeValues["status"] = status;

            var vm = new AdminUsersIndexViewModel
            {
                Search = search,
                Status = normalizedStatus,
                Users = paged.Items.Select(u => u.ToViewModel()).ToList(),
                CurrentAdminId = CurrentUserId,
                Pagination = new PaginationViewModel
                {
                    CurrentPage = paged.Page,
                    TotalPages = paged.TotalPages,
                    TotalItems = paged.TotalCount,
                    PageSize = paged.PageSize,
                    Action = nameof(Index),
                    Controller = "Users",
                    RouteValues = routeValues
                }
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Block(Guid id, string? reason, string? returnUrl, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var finalReason = string.IsNullOrWhiteSpace(reason) ? "Administrative block" : reason;
            _logger.LogInformation("Admin {AdminId} blocking user {UserId}. Reason: {Reason}", CurrentUserId, id, finalReason);

            var result = await _adminUserService.BlockUserAsync(CurrentUserId, new BlockUserDto { UserId = id, Reason = finalReason }, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = "User account has been blocked and active sessions terminated.";
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unblock(Guid id, string? returnUrl, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            _logger.LogInformation("Admin {AdminId} unblocking user {UserId}", CurrentUserId, id);

            var result = await _adminUserService.UnblockUserAsync(CurrentUserId, id, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = "User account access restored successfully.";
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Index));
        }
    }
}
