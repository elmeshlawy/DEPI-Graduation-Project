using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Areas.Admin.Extensions;
using SwapIt.PL.ViewModels.Admin;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Areas.Admin.Controllers
{
    public class DashboardController : AdminBaseController
    {
        private readonly IAdminDashboardService _dashboardService;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(
            IAdminDashboardService dashboardService,
            ILogger<DashboardController> logger)
        {
            _dashboardService = dashboardService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct = default)
        {
            var result = await _dashboardService.GetDashboardAsync(CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(new AdminDashboardViewModel());
            }

            return View(result.Value.ToViewModel());
        }
    }
}
