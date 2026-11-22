using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Areas.Admin.Extensions;
using SwapIt.PL.ViewModels.Admin;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Areas.Admin.Controllers
{
    public class SettingsController : AdminBaseController
    {
        private readonly IAdminSettingsService _adminSettingsService;
        private readonly ILogger<SettingsController> _logger;

        public SettingsController(
            IAdminSettingsService adminSettingsService,
            ILogger<SettingsController> logger)
        {
            _adminSettingsService = adminSettingsService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Fees(CancellationToken ct = default)
        {
            var result = await _adminSettingsService.GetFeeSettingsAsync(CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(new AdminFeeSettingsViewModel());
            }

            return View(result.Value.ToViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Fees(AdminFeeSettingsViewModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                var current = await _adminSettingsService.GetFeeSettingsAsync(CurrentUserId, ct);
                if (current.IsSuccess)
                {
                    model.UpdatedAt = current.Value.UpdatedAt;
                    model.UpdatedByAdminName = current.Value.UpdatedByAdminName;
                }

                return View(model);
            }

            _logger.LogInformation("Admin {AdminId} updating platform fee settings", CurrentUserId);

            var dto = new UpdateFeeSettingsDto
            {
                SwapFeePerParty = model.SwapFeePerParty,
                SaleCommissionPercent = model.SaleCommissionPercent,
                ShippingFee = model.ShippingFee
            };

            var result = await _adminSettingsService.UpdateFeeSettingsAsync(CurrentUserId, dto, ct);
            if (!result.IsSuccess)
            {
                AddErrors(result);
                var current = await _adminSettingsService.GetFeeSettingsAsync(CurrentUserId, ct);
                if (current.IsSuccess)
                {
                    model.UpdatedAt = current.Value.UpdatedAt;
                    model.UpdatedByAdminName = current.Value.UpdatedByAdminName;
                }

                return View(model);
            }

            TempData["Success"] = "Platform fee settings updated successfully.";
            return RedirectToAction(nameof(Fees));
        }
    }
}
