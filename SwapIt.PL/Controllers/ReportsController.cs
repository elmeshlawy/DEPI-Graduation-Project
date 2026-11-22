using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.DTOs.Trust;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models.Enums;
using SwapIt.PL.ViewModels;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    [Authorize]
    public class ReportsController : BaseController
    {
        private readonly IReportService _reportService;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(
            IReportService reportService,
            ILogger<ReportsController> logger)
        {
            _reportService = reportService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Create(ReportTargetType targetType, Guid targetId, string? targetName = null)
        {
            if (targetId == Guid.Empty)
            {
                return NotFound();
            }

            var vm = new ReportFormViewModel
            {
                TargetType = targetType,
                TargetId = targetId,
                TargetTitleOrName = targetName ?? $"{targetType} #{targetId}"
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReportFormViewModel model, CancellationToken ct = default)
        {
            if (model.TargetId == Guid.Empty)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var dto = new CreateReportDto
            {
                TargetType = model.TargetType,
                TargetId = model.TargetId,
                Reason = model.Reason,
                Description = model.Description
            };

            var result = await _reportService.CreateReportAsync(dto, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(model);
            }

            TempData["Success"] = "Your report has been submitted to SwapIt Trust & Safety team. Thank you for keeping our community safe.";
            return RedirectToAction("Index", "Home");
        }
    }
}
