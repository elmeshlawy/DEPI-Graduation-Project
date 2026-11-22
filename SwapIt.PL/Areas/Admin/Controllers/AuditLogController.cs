using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Areas.Admin.Extensions;
using SwapIt.PL.ViewModels;
using SwapIt.PL.ViewModels.Admin;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Areas.Admin.Controllers
{
    public class AuditLogController : AdminBaseController
    {
        private readonly IAuditQueryService _auditQueryService;
        private readonly ILogger<AuditLogController> _logger;

        public AuditLogController(
            IAuditQueryService auditQueryService,
            ILogger<AuditLogController> logger)
        {
            _auditQueryService = auditQueryService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] AdminAuditLogFilterViewModel filter, CancellationToken ct = default)
        {
            filter ??= new AdminAuditLogFilterViewModel();

            var filterDto = new AdminAuditLogFilterDto
            {
                Search = filter.Search,
                EntityType = filter.EntityType,
                Action = filter.Action,
                FromDate = filter.FromDate,
                ToDate = filter.ToDate,
                Page = filter.Page < 1 ? 1 : filter.Page,
                PageSize = 20
            };

            var result = await _auditQueryService.GetAuditLogsAsync(CurrentUserId, filterDto, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(new AdminAuditLogIndexViewModel { Filter = filter });
            }

            var paged = result.Value.PagedLogs;
            var routeValues = new Dictionary<string, string>();
            if (!string.IsNullOrWhiteSpace(filter.Search)) routeValues["search"] = filter.Search;
            if (!string.IsNullOrWhiteSpace(filter.EntityType)) routeValues["entityType"] = filter.EntityType;
            if (!string.IsNullOrWhiteSpace(filter.Action)) routeValues["action"] = filter.Action;
            if (filter.FromDate.HasValue) routeValues["fromDate"] = filter.FromDate.Value.ToString("yyyy-MM-dd");
            if (filter.ToDate.HasValue) routeValues["toDate"] = filter.ToDate.Value.ToString("yyyy-MM-dd");

            var vm = new AdminAuditLogIndexViewModel
            {
                Filter = filter,
                Logs = paged.Items.Select(l => l.ToViewModel()).ToList(),
                EntityTypes = result.Value.EntityTypes != null ? new List<string>(result.Value.EntityTypes) : new(),
                Actions = result.Value.Actions != null ? new List<string>(result.Value.Actions) : new(),
                Pagination = new PaginationViewModel
                {
                    CurrentPage = paged.Page,
                    TotalPages = paged.TotalPages,
                    TotalItems = paged.TotalCount,
                    PageSize = paged.PageSize,
                    Action = nameof(Index),
                    Controller = "AuditLog",
                    RouteValues = routeValues
                }
            };

            return View(vm);
        }
    }
}
