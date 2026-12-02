using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Swap;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    [Authorize(Roles = "User")]
    [Route("[controller]")]
    [Route("SwapProposals")]
    public class SwapsController : BaseController
    {
        private readonly ISwapService _swapService;
        private readonly ILogger<SwapsController> _logger;

        public SwapsController(
            ISwapService swapService,
            ILogger<SwapsController> logger)
        {
            _swapService = swapService;
            _logger = logger;
        }

        [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index([FromQuery] string? tab = "received", CancellationToken ct = default)
        {
            var result = await _swapService.GetProposalsSummaryAsync(CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View("Index", new SwapProposalsTabsViewModel
                {
                    ActiveTab = tab ?? "received"
                });
            }

            var activeTab = string.Equals(tab, "sent", StringComparison.OrdinalIgnoreCase) ? "sent" : "received";
            var vm = new SwapProposalsTabsViewModel
            {
                ActiveTab = activeTab,
                ReceivedProposals = result.Value.ReceivedProposals.Select(x => x.ToViewModel()).ToList(),
                SentProposals = result.Value.SentProposals.Select(x => x.ToViewModel()).ToList(),
                ReceivedCount = result.Value.ReceivedCount,
                SentCount = result.Value.SentCount
            };

            return View("Index", vm);
        }

        [HttpGet("Received")]
        public async Task<IActionResult> Received(CancellationToken ct = default)
        {
            var result = await _swapService.GetProposalsSummaryAsync(CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View("Received", new SwapProposalsTabsViewModel { ActiveTab = "received" });
            }

            var vm = new SwapProposalsTabsViewModel
            {
                ActiveTab = "received",
                ReceivedProposals = result.Value.ReceivedProposals.Select(x => x.ToViewModel()).ToList(),
                SentProposals = result.Value.SentProposals.Select(x => x.ToViewModel()).ToList(),
                ReceivedCount = result.Value.ReceivedCount,
                SentCount = result.Value.SentCount
            };

            return View("Received", vm);
        }

        [HttpGet("Sent")]
        public async Task<IActionResult> Sent(CancellationToken ct = default)
        {
            var result = await _swapService.GetProposalsSummaryAsync(CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View("Sent", new SwapProposalsTabsViewModel { ActiveTab = "sent" });
            }

            var vm = new SwapProposalsTabsViewModel
            {
                ActiveTab = "sent",
                ReceivedProposals = result.Value.ReceivedProposals.Select(x => x.ToViewModel()).ToList(),
                SentProposals = result.Value.SentProposals.Select(x => x.ToViewModel()).ToList(),
                ReceivedCount = result.Value.ReceivedCount,
                SentCount = result.Value.SentCount
            };

            return View("Sent", vm);
        }

        [HttpGet("Create")]
        public IActionResult Create([FromQuery] Guid targetListingId)
        {
            if (targetListingId == Guid.Empty)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Propose), new { targetListingId });
        }

        [HttpGet("Propose")]
        public async Task<IActionResult> Propose([FromQuery] Guid targetListingId, CancellationToken ct = default)
        {
            if (targetListingId == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapService.GetProposalContextAsync(targetListingId, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                if (result.ErrorCode == ErrorCode.NotFound)
                {
                    return NotFound();
                }

                HandleFailure(result);
                return RedirectToAction("Details", "Listings", new { id = targetListingId });
            }

            var vm = result.Value.ToViewModel();
            return View(vm);
        }

        [HttpPost("Propose")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Propose(ProposeSwapViewModel model, CancellationToken ct = default)
        {
            if (model.TargetListingId == Guid.Empty)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var contextResult = await _swapService.GetProposalContextAsync(model.TargetListingId, CurrentUserId, ct);
                if (contextResult.IsSuccess)
                {
                    var vm = contextResult.Value.ToViewModel();
                    vm.SelectedOfferedListingId = model.SelectedOfferedListingId;
                    vm.CashTopUpOffered = model.CashTopUpOffered;
                    vm.Message = model.Message;
                    return View(vm);
                }

                return View(model);
            }

            var dto = new SubmitSwapProposalDto
            {
                TargetListingId = model.TargetListingId,
                OfferedListingId = model.SelectedOfferedListingId,
                CashTopUpOffered = model.CashTopUpOffered,
                Message = model.Message
            };

            var result = await _swapService.ProposeSwapAsync(dto, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                var contextResult = await _swapService.GetProposalContextAsync(model.TargetListingId, CurrentUserId, ct);
                if (contextResult.IsSuccess)
                {
                    var vm = contextResult.Value.ToViewModel();
                    vm.SelectedOfferedListingId = model.SelectedOfferedListingId;
                    vm.CashTopUpOffered = model.CashTopUpOffered;
                    vm.Message = model.Message;
                    return View(vm);
                }

                return View(model);
            }

            TempData["Success"] = "Your swap proposal has been sent to the owner!";
            return RedirectToAction(nameof(Sent));
        }

        [HttpPost("Accept/{id:guid?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapService.AcceptProposalAsync(id, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return RedirectToAction(nameof(Received));
            }

            TempData["Success"] = "Swap proposal accepted! Please confirm your delivery details.";
            var orderId = result.Value;
            return RedirectToAction("Confirm", "SwapOrders", new { id = orderId });
        }

        [HttpPost("Reject/{id:guid?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(Guid id, string? reason, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapService.RejectProposalAsync(id, CurrentUserId, reason, ct);
            return HandleResult(
                result,
                "Swap proposal declined.",
                () => RedirectToAction(nameof(Received)));
        }

        [HttpPost("Cancel/{id:guid?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapService.CancelProposalAsync(id, CurrentUserId, ct);
            return HandleResult(
                result,
                "Swap proposal withdrawn.",
                () => RedirectToAction(nameof(Sent)));
        }
    }
}
