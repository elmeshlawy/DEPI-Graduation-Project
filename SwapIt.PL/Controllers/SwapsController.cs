using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Address;
using SwapIt.BLL.DTOs.Swap;
using SwapIt.BLL.DTOs.Wallet;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models.Enums;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Collections.Generic;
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
        private readonly ISwapOrderService _swapOrderService;
        private readonly IAddressService _addressService;
        private readonly IWalletService _walletService;
        private readonly IReviewService _reviewService;
        private readonly ILogger<SwapsController> _logger;

        public SwapsController(
            ISwapService swapService,
            ISwapOrderService swapOrderService,
            IAddressService addressService,
            IWalletService walletService,
            IReviewService reviewService,
            ILogger<SwapsController> logger)
        {
            _swapService = swapService;
            _swapOrderService = swapOrderService;
            _addressService = addressService;
            _walletService = walletService;
            _reviewService = reviewService;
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
            vm.PriceDifferenceDirection = vm.TargetPriceDifferenceDirection;
            vm.CashTopUpOffered = vm.TargetPriceDifferenceDirection == PriceDifferenceDirection.None
                ? 0m
                : vm.TargetCashTopUpRequested;
            return View("Workspace", BuildProposeWorkspace(vm));
        }

        [HttpPost("Propose")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Propose(ProposeSwapViewModel model, CancellationToken ct = default)
        {
            if (model.TargetListingId == Guid.Empty)
            {
                return NotFound();
            }

            if (model.CashTopUpOffered.HasValue && model.CashTopUpOffered.Value < 0m)
            {
                ModelState.AddModelError(nameof(model.CashTopUpOffered), "Price difference cannot be negative.");
            }
            else if (model.PriceDifferenceDirection is PriceDifferenceDirection.OwnerPays or PriceDifferenceDirection.OwnerReceives &&
                     (!model.CashTopUpOffered.HasValue || model.CashTopUpOffered.Value <= 0m))
            {
                ModelState.AddModelError(nameof(model.CashTopUpOffered), "Please enter a positive price difference amount greater than EGP 0.");
            }

            if (!ModelState.IsValid)
            {
                var contextResult = await _swapService.GetProposalContextAsync(model.TargetListingId, CurrentUserId, ct);
                if (contextResult.IsSuccess)
                {
                    var vm = contextResult.Value.ToViewModel();
                    vm.SelectedOfferedListingId = model.SelectedOfferedListingId;
                    vm.PriceDifferenceDirection = model.PriceDifferenceDirection;
                    vm.CashTopUpOffered = model.CashTopUpOffered;
                    vm.Message = model.Message;
                    return View("Workspace", BuildProposeWorkspace(vm));
                }

                return View("Workspace", BuildProposeWorkspace(model));
            }

            var normalizedAmount = model.PriceDifferenceDirection == PriceDifferenceDirection.None
                ? 0m
                : Math.Round(model.CashTopUpOffered ?? 0m, 2, MidpointRounding.AwayFromZero);

            var dto = new SubmitSwapProposalDto
            {
                TargetListingId = model.TargetListingId,
                OfferedListingId = model.SelectedOfferedListingId,
                PriceDifferenceDirection = model.PriceDifferenceDirection,
                CashTopUpOffered = normalizedAmount,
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
                    vm.PriceDifferenceDirection = model.PriceDifferenceDirection;
                    vm.CashTopUpOffered = model.CashTopUpOffered;
                    vm.Message = model.Message;
                    return View("Workspace", BuildProposeWorkspace(vm));
                }

                return View("Workspace", BuildProposeWorkspace(model));
            }

            TempData["Success"] = "Your swap proposal has been sent! You can track and complete the entire exchange from this page.";
            return RedirectToAction(nameof(Deal), new { proposalId = result.Value });
        }

        [HttpGet("Deal")]
        public async Task<IActionResult> Deal([FromQuery] Guid? proposalId, [FromQuery] Guid? orderId, CancellationToken ct = default)
        {
            var workspaceRes = await BuildWorkspaceAsync(proposalId, orderId, ct);
            if (!workspaceRes.IsSuccess)
            {
                if (workspaceRes.ErrorCode == ErrorCode.NotFound)
                {
                    return NotFound();
                }

                HandleFailure(workspaceRes);
                return RedirectToAction(nameof(Index));
            }

            return View("Workspace", workspaceRes.Value);
        }

        [HttpGet("WorkspaceState")]
        public async Task<IActionResult> WorkspaceState([FromQuery] Guid? proposalId, [FromQuery] Guid? orderId, CancellationToken ct = default)
        {
            if (orderId.HasValue && orderId.Value != Guid.Empty)
            {
                var orderRes = await _swapOrderService.GetSwapOrderDetailsAsync(orderId.Value, CurrentUserId, ct);
                if (!orderRes.IsSuccess)
                {
                    return NotFound();
                }

                var d = orderRes.Value;
                var stage = d.Status switch
                {
                    OrderStatus.AwaitingConfirmation => SwapWorkspaceStage.OrderAwaitingConfirmation,
                    OrderStatus.Confirmed => SwapWorkspaceStage.OrderConfirmed,
                    OrderStatus.Shipped => SwapWorkspaceStage.OrderShipped,
                    OrderStatus.Delivered => SwapWorkspaceStage.OrderDelivered,
                    OrderStatus.Completed => SwapWorkspaceStage.OrderCompleted,
                    OrderStatus.Cancelled => SwapWorkspaceStage.OrderCancelled,
                    _ => SwapWorkspaceStage.OrderAwaitingConfirmation
                };

                return Json(new
                {
                    stage = stage.ToString(),
                    status = d.Status.ToString(),
                    orderId = d.OrderId,
                    myConfirmed = d.MyConfirmed,
                    otherPartyConfirmed = d.OtherPartyConfirmed,
                    myReceiptConfirmed = d.MyReceiptConfirmed,
                    otherReceiptConfirmed = d.OtherReceiptConfirmed,
                    courierName = d.CourierName,
                    trackingNumber = d.TrackingNumber,
                    walletBalance = d.WalletBalance
                });
            }

            if (proposalId.HasValue && proposalId.Value != Guid.Empty)
            {
                var propRes = await _swapService.GetProposalDetailsAsync(proposalId.Value, CurrentUserId, ct);
                if (!propRes.IsSuccess)
                {
                    return NotFound();
                }

                var p = propRes.Value;
                if (p.OrderId.HasValue && p.OrderId.Value != Guid.Empty)
                {
                    return Json(new
                    {
                        stage = SwapWorkspaceStage.OrderAwaitingConfirmation.ToString(),
                        status = ProposalStatus.Accepted.ToString(),
                        orderId = p.OrderId.Value
                    });
                }

                return Json(new
                {
                    stage = (p.Status == ProposalStatus.Pending ? SwapWorkspaceStage.ProposalPending : SwapWorkspaceStage.ProposalClosed).ToString(),
                    status = p.Status.ToString(),
                    orderId = (Guid?)null
                });
            }

            return BadRequest();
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
                return RedirectToAction(nameof(Deal), new { proposalId = id });
            }

            TempData["Success"] = "Swap proposal accepted! Confirm your delivery address and pay via wallet below.";
            return RedirectToAction(nameof(Deal), new { orderId = result.Value });
        }

        [HttpPost("Reject/{id:guid?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(Guid id, string? reason, bool stayOnWorkspace = false, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapService.RejectProposalAsync(id, CurrentUserId, reason, ct);
            return HandleResult(
                result,
                "Swap proposal declined.",
                () => stayOnWorkspace
                    ? RedirectToAction(nameof(Deal), new { proposalId = id })
                    : RedirectToAction(nameof(Received)));
        }

        [HttpPost("Cancel/{id:guid?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid id, bool stayOnWorkspace = false, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapService.CancelProposalAsync(id, CurrentUserId, ct);
            return HandleResult(
                result,
                "Swap proposal withdrawn.",
                () => stayOnWorkspace
                    ? RedirectToAction(nameof(Deal), new { proposalId = id })
                    : RedirectToAction(nameof(Sent)));
        }

        [HttpPost("ConfirmOrder")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmOrder(Guid orderId, Guid selectedAddressId, PaymentMethod? paymentMethod, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            if (paymentMethod.HasValue && paymentMethod.Value != PaymentMethod.Wallet)
            {
                ModelState.AddModelError(string.Empty, "Wallet is the only supported payment method for swap orders. Cash and direct card payments are not accepted.");
            }

            if (selectedAddressId == Guid.Empty)
            {
                ModelState.AddModelError(nameof(SwapWorkspaceViewModel.SelectedAddressId), "Please select or add a delivery address.");
            }

            if (!ModelState.IsValid)
            {
                var failVm = await BuildWorkspaceAsync(null, orderId, ct);
                if (!failVm.IsSuccess)
                {
                    HandleFailure(failVm);
                    return RedirectToAction(nameof(Index));
                }

                failVm.Value.SelectedAddressId = selectedAddressId;
                return View("Workspace", failVm.Value);
            }

            var dto = new ConfirmSwapOrderDto
            {
                OrderId = orderId,
                DeliveryAddressId = selectedAddressId,
                PaymentMethod = paymentMethod
            };

            var result = await _swapOrderService.ConfirmSwapOrderDetailsAsync(dto, CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                var failVm = await BuildWorkspaceAsync(null, orderId, ct);
                if (!failVm.IsSuccess)
                {
                    return RedirectToAction(nameof(Deal), new { orderId });
                }

                failVm.Value.SelectedAddressId = selectedAddressId;
                return View("Workspace", failVm.Value);
            }

            TempData["Success"] = "Wallet payment processed and delivery details confirmed!";
            return RedirectToAction(nameof(Deal), new { orderId });
        }

        [HttpPost("ConfirmReceipt")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceipt(Guid orderId, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapOrderService.ConfirmSwapReceiptAsync(orderId, CurrentUserId, ct);
            return HandleResult(
                result,
                "Receipt confirmed! Thank you for completing your swap.",
                () => RedirectToAction(nameof(Deal), new { orderId }));
        }

        [HttpPost("RecordLateReceipt")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordLateReceipt(Guid orderId, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _swapOrderService.RecordLateSwapReceiptAsync(orderId, CurrentUserId, ct);
            return HandleResult(
                result,
                "Late receipt confirmation recorded and audited.",
                () => RedirectToAction(nameof(Deal), new { orderId }));
        }

        [HttpPost("CancelOrder")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(Guid orderId, string? cancelReason, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return NotFound();
            }

            var finalReason = string.IsNullOrWhiteSpace(cancelReason) ? "Cancelled by participant" : cancelReason.Trim();
            var result = await _swapOrderService.CancelSwapOrderAsync(orderId, CurrentUserId, finalReason, ct);
            return HandleResult(
                result,
                "Swap order cancelled and wallet payments refunded.",
                () => RedirectToAction(nameof(Deal), new { orderId }));
        }

        [HttpPost("AddAddressInline")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAddressInline(AddressFormViewModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .ToList();
                return Json(new { success = false, message = errors.FirstOrDefault() ?? "Please check the address fields.", errors });
            }

            var dto = new AddressDto
            {
                Label = model.Label.Trim(),
                Governorate = model.Governorate.Trim(),
                City = model.City.Trim(),
                Street = model.Street.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                IsDefault = model.IsDefault
            };

            var res = await _addressService.CreateAsync(CurrentUserId, dto, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return Json(new { success = false, message = res.Message, errors = new[] { res.Message } });
            }

            var created = res.Data;
            return Json(new
            {
                success = true,
                address = new
                {
                    id = created.Id,
                    label = created.Label,
                    governorate = created.Governorate,
                    city = created.City,
                    street = created.Street,
                    phoneNumber = created.PhoneNumber,
                    isDefault = created.IsDefault
                }
            });
        }

        [HttpPost("TopUpInline")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TopUpInline(Guid orderId, string testCardId, decimal amount, string? idempotencyKey, CancellationToken ct = default)
        {
            if (orderId == Guid.Empty)
            {
                return Json(new { success = false, message = "Swap order not specified." });
            }

            var confirmRes = await _swapOrderService.GetSwapOrderConfirmContextAsync(orderId, CurrentUserId, ct);
            if (!confirmRes.IsSuccess)
            {
                return Json(new { success = false, message = confirmRes.Message });
            }

            var topUpRes = await _walletService.TopUpFromCardAsync(CurrentUserId, new WalletCardOperationDto
            {
                TestCardId = testCardId,
                Amount = amount,
                IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.NewGuid().ToString("N") : idempotencyKey.Trim()
            }, ct);

            if (!topUpRes.IsSuccess)
            {
                return Json(new { success = false, message = topUpRes.Message });
            }

            var newBalance = topUpRes.Value.NewBalance;
            var totalDue = confirmRes.Value.TotalAmountToPay;
            var shortfall = Math.Max(0m, totalDue - newBalance);

            return Json(new
            {
                success = true,
                message = $"Added EGP {amount:N2} to your wallet. Available balance: EGP {newBalance:N2}. Click 'Pay with Wallet & Confirm' to proceed.",
                newBalance,
                totalAmountToPay = totalDue,
                shortfall,
                hasSufficientFunds = newBalance >= totalDue
            });
        }

        private async Task<Result<SwapWorkspaceViewModel>> BuildWorkspaceAsync(Guid? proposalId, Guid? orderId, CancellationToken ct)
        {
            if (orderId.HasValue && orderId.Value != Guid.Empty)
            {
                var orderRes = await _swapOrderService.GetSwapOrderDetailsAsync(orderId.Value, CurrentUserId, ct);
                if (!orderRes.IsSuccess)
                {
                    return Result.Fail<SwapWorkspaceViewModel>(orderRes.ErrorCode, orderRes.Message);
                }

                var vm = orderRes.Value.ToWorkspaceViewModel();
                var reviewResult = await _reviewService.HasUserReviewedOrderAsync(orderId.Value, CurrentUserId, ct);
                if (reviewResult.IsSuccess)
                {
                    vm.HasReviewed = reviewResult.Value;
                }

                return Result.Ok(vm);
            }

            if (proposalId.HasValue && proposalId.Value != Guid.Empty)
            {
                var propRes = await _swapService.GetProposalDetailsAsync(proposalId.Value, CurrentUserId, ct);
                if (!propRes.IsSuccess)
                {
                    return Result.Fail<SwapWorkspaceViewModel>(propRes.ErrorCode, propRes.Message);
                }

                if (propRes.Value.OrderId.HasValue && propRes.Value.OrderId.Value != Guid.Empty)
                {
                    var orderRes = await _swapOrderService.GetSwapOrderDetailsAsync(propRes.Value.OrderId.Value, CurrentUserId, ct);
                    if (orderRes.IsSuccess)
                    {
                        var orderVm = orderRes.Value.ToWorkspaceViewModel();
                        var reviewResult = await _reviewService.HasUserReviewedOrderAsync(propRes.Value.OrderId.Value, CurrentUserId, ct);
                        if (reviewResult.IsSuccess)
                        {
                            orderVm.HasReviewed = reviewResult.Value;
                        }
                        return Result.Ok(orderVm);
                    }
                }

                return Result.Ok(propRes.Value.ToWorkspaceViewModel());
            }

            return Result.Fail<SwapWorkspaceViewModel>(ErrorCode.NotFound, "Swap proposal or order not found.");
        }

        private static SwapWorkspaceViewModel BuildProposeWorkspace(ProposeSwapViewModel proposeVm)
        {
            return new SwapWorkspaceViewModel
            {
                Stage = SwapWorkspaceStage.Propose,
                MyRole = PartyRole.Proposer,
                OtherItemTitle = proposeVm.TargetListingTitle,
                OtherItemImagePath = proposeVm.TargetListingImagePath,
                OtherItemCondition = proposeVm.TargetCondition,
                OtherUserName = proposeVm.TargetOwnerName,
                OtherUserRating = proposeVm.TargetOwnerRating,
                OtherUserGovernorate = proposeVm.TargetGovernorate,
                PriceDifferenceDirection = proposeVm.PriceDifferenceDirection,
                PriceDifferenceAmount = proposeVm.CashTopUpOffered ?? 0m,
                ProposeForm = proposeVm
            };
        }
    }
}
