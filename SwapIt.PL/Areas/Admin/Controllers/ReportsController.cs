using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models.Enums;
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
    public class ReportsController : AdminBaseController
    {
        private readonly IRevenueReportService _revenueReportService;
        private readonly IAdminReportService _adminReportService;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(
            IRevenueReportService revenueReportService,
            IAdminReportService adminReportService,
            ILogger<ReportsController> logger)
        {
            _revenueReportService = revenueReportService;
            _adminReportService = adminReportService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return RedirectToAction(nameof(Revenue));
        }

        [HttpGet]
        public async Task<IActionResult> Revenue(DateTime? fromDate, DateTime? toDate, int page = 1, CancellationToken ct = default)
        {
            var result = await _revenueReportService.GetRevenueReportAsync(CurrentUserId, fromDate, toDate, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(new AdminRevenueReportViewModel
                {
                    FromDate = fromDate,
                    ToDate = toDate
                });
            }

            var vm = result.Value.ToViewModel();

            // Paginate orders in view model
            const int pageSize = 15;
            page = page < 1 ? 1 : page;
            var allOrders = vm.Orders.ToList();
            var totalOrders = allOrders.Count;
            var totalPages = pageSize > 0 ? (int)Math.Ceiling((double)totalOrders / pageSize) : 1;
            vm.Orders = allOrders.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var routeValues = new Dictionary<string, string>();
            if (fromDate.HasValue) routeValues["fromDate"] = fromDate.Value.ToString("yyyy-MM-dd");
            if (toDate.HasValue) routeValues["toDate"] = toDate.Value.ToString("yyyy-MM-dd");

            vm.Pagination = new PaginationViewModel
            {
                CurrentPage = page,
                TotalPages = totalPages > 0 ? totalPages : 1,
                TotalItems = totalOrders,
                PageSize = pageSize,
                Action = nameof(Revenue),
                Controller = "Reports",
                RouteValues = routeValues
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ExportRevenueCsv(DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
        {
            var result = await _revenueReportService.GetRevenueReportAsync(CurrentUserId, fromDate, toDate, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return RedirectToAction(nameof(Revenue), new { fromDate, toDate });
            }

            var report = result.Value;
            var headers = new[]
            {
                "Order Number",
                "Order Type",
                "Order Total (EGP)",
                "Platform Fee (EGP)",
                "Shipping Fee (EGP)",
                "Completed At",
                "Parties"
            };

            var rows = report.Orders.Select(o => new[]
            {
                o.OrderNumber,
                o.Type.ToString(),
                o.OrderTotal.ToString("F2"),
                o.PlatformFeeEarned.ToString("F2"),
                o.ShippingFee.ToString("F2"),
                o.CompletedAt.ToString("yyyy-MM-dd HH:mm"),
                o.PartiesSummary
            });

            var bytes = CsvWriter.WriteCsv(headers, rows);
            var fromStr = report.FromDate?.ToString("yyyyMMdd") ?? "start";
            var toStr = report.ToDate?.ToString("yyyyMMdd") ?? "end";
            var fileName = $"revenue-report-{fromStr}-{toStr}.csv";

            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        [HttpGet]
        public async Task<IActionResult> Moderation(ReportStatus? status, ReportTargetType? targetType, int page = 1, CancellationToken ct = default)
        {
            const int pageSize = 15;
            page = page < 1 ? 1 : page;

            var filter = new AdminReportFilterDto
            {
                Status = status,
                TargetType = targetType,
                Page = page,
                PageSize = pageSize
            };

            var result = await _adminReportService.GetReportsAsync(CurrentUserId, filter, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(new AdminModerationReportsIndexViewModel
                {
                    Status = status,
                    TargetType = targetType
                });
            }

            var paged = result.Value;
            var routeValues = new Dictionary<string, string>();
            if (status.HasValue) routeValues["status"] = status.Value.ToString();
            if (targetType.HasValue) routeValues["targetType"] = targetType.Value.ToString();

            var vm = new AdminModerationReportsIndexViewModel
            {
                Reports = paged.Items.Select(r => r.ToViewModel()).ToList(),
                Status = status,
                TargetType = targetType,
                Pagination = new PaginationViewModel
                {
                    CurrentPage = paged.Page,
                    TotalPages = paged.TotalPages > 0 ? paged.TotalPages : 1,
                    TotalItems = paged.TotalCount,
                    PageSize = pageSize,
                    Action = nameof(Moderation),
                    Controller = "Reports",
                    RouteValues = routeValues
                }
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkReviewed(ResolveReportViewModel vm, string? returnUrl, CancellationToken ct = default)
        {
            if (!ModelState.IsValid || vm.ReportId == Guid.Empty)
            {
                TempData["Error"] = "Invalid report resolution submission.";
                return RedirectToLocalOrFallback(returnUrl, nameof(Moderation));
            }

            var dto = new ResolveReportDto
            {
                ReportId = vm.ReportId,
                AdminNote = vm.AdminNote
            };

            var result = await _adminReportService.MarkReviewedAsync(CurrentUserId, dto, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = "Report marked as reviewed successfully.";
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Moderation));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Dismiss(ResolveReportViewModel vm, string? returnUrl, CancellationToken ct = default)
        {
            if (!ModelState.IsValid || vm.ReportId == Guid.Empty)
            {
                TempData["Error"] = "Invalid report dismissal submission.";
                return RedirectToLocalOrFallback(returnUrl, nameof(Moderation));
            }

            var dto = new ResolveReportDto
            {
                ReportId = vm.ReportId,
                AdminNote = vm.AdminNote
            };

            var result = await _adminReportService.DismissReportAsync(CurrentUserId, dto, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = "Report dismissed.";
            }

            return RedirectToLocalOrFallback(returnUrl, nameof(Moderation));
        }
    }
}
