using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.DTOs.Wallet;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.ViewModels;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    [Authorize(Roles = "User")]
    public class WalletController : BaseController
    {
        private readonly IWalletService _walletService;

        public WalletController(IWalletService walletService)
        {
            _walletService = walletService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var res = await _walletService.GetWalletSummaryAsync(CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return HandleFailure(res, "Index", "Home");
            }

            var vm = new WalletIndexViewModel
            {
                AvailableBalance = res.Data.AvailableBalance,
                Transactions = res.Data.Transactions.Select(t => new WalletTransactionItemViewModel
                {
                    Id = t.Id,
                    Type = t.Type,
                    Status = t.Status,
                    Amount = t.Amount,
                    BalanceAfter = t.BalanceAfter,
                    Reference = t.Reference,
                    OrderId = t.OrderId,
                    OrderNumber = t.OrderNumber,
                    OrderType = t.OrderType,
                    CardBrand = t.CardBrand,
                    CardLast4 = t.CardLast4,
                    Description = t.Description,
                    CreatedAt = t.CreatedAt
                }).ToList()
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> TopUp(decimal? amount = null, string? returnUrl = null, CancellationToken ct = default)
        {
            var res = await _walletService.GetWalletSummaryAsync(CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return HandleFailure(res, "Index", "Home");
            }

            var safeReturnUrl = !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            var prefillAmount = amount.HasValue && amount.Value > 0m
                ? Math.Round(amount.Value, 2, MidpointRounding.AwayFromZero)
                : 0m;

            var vm = new TopUpViewModel
            {
                AvailableBalance = res.Data.AvailableBalance,
                TestCardId = TestCardCatalog.DefaultApprovedCardId,
                Amount = prefillAmount,
                ReturnUrl = safeReturnUrl,
                TestCards = TestCardCatalog.All
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> ReviewTopUp(TopUpViewModel model, CancellationToken ct)
        {
            var summaryRes = await _walletService.GetWalletSummaryAsync(CurrentUserId, ct);
            model.AvailableBalance = summaryRes.IsSuccess && summaryRes.Data != null ? summaryRes.Data.AvailableBalance : 0m;
            model.TestCards = TestCardCatalog.All;
            model.ReturnUrl = !string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl : null;

            var card = TestCardCatalog.FindById(model.TestCardId);
            if (card == null)
            {
                ModelState.AddModelError(nameof(model.TestCardId), "Please choose a valid test card.");
            }

            if (model.Amount <= 0m)
            {
                ModelState.AddModelError(nameof(model.Amount), "Enter a positive top-up amount.");
            }

            if (!ModelState.IsValid || card == null)
            {
                return View("TopUp", model);
            }

            var reviewVm = new ReviewTopUpViewModel
            {
                CurrentBalance = model.AvailableBalance,
                TestCardId = card.Id,
                CardBrand = card.Brand,
                CardLast4 = card.Last4,
                CardLabel = card.Label,
                Amount = Math.Round(model.Amount, 2, MidpointRounding.AwayFromZero),
                IdempotencyKey = Guid.NewGuid().ToString("N"),
                ReturnUrl = model.ReturnUrl
            };

            return View("ReviewTopUp", reviewVm);
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmTopUp(ReviewTopUpViewModel model, CancellationToken ct)
        {
            var safeReturnUrl = !string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl : null;

            var res = await _walletService.TopUpFromCardAsync(CurrentUserId, new WalletCardOperationDto
            {
                TestCardId = model.TestCardId,
                Amount = model.Amount,
                IdempotencyKey = model.IdempotencyKey
            }, ct);

            if (!res.IsSuccess || res.Data == null)
            {
                TempData["Error"] = res.Message;
                return RedirectToAction(nameof(TopUp), new { amount = model.Amount, returnUrl = safeReturnUrl });
            }

            TempData["Success"] = $"Added EGP {res.Data.Transaction.Amount:N2} to your wallet.";

            if (safeReturnUrl != null)
            {
                return Redirect(safeReturnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Withdraw(CancellationToken ct)
        {
            var res = await _walletService.GetWalletSummaryAsync(CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return HandleFailure(res, "Index", "Home");
            }

            var vm = new WithdrawViewModel
            {
                AvailableBalance = res.Data.AvailableBalance,
                TestCardId = TestCardCatalog.DefaultApprovedCardId,
                Amount = 0m,
                IdempotencyKey = Guid.NewGuid().ToString("N"),
                TestCards = TestCardCatalog.All
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Withdraw(WithdrawViewModel model, CancellationToken ct)
        {
            var summaryRes = await _walletService.GetWalletSummaryAsync(CurrentUserId, ct);
            model.AvailableBalance = summaryRes.IsSuccess && summaryRes.Data != null ? summaryRes.Data.AvailableBalance : 0m;
            model.TestCards = TestCardCatalog.All;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var res = await _walletService.WithdrawToCardAsync(CurrentUserId, new WalletCardOperationDto
            {
                TestCardId = model.TestCardId,
                Amount = model.Amount,
                IdempotencyKey = model.IdempotencyKey
            }, ct);

            if (!res.IsSuccess || res.Data == null)
            {
                AddErrors(res);
                // Refresh idempotency key so the user can adjust the amount/card and submit a new attempt
                model.IdempotencyKey = Guid.NewGuid().ToString("N");
                var latestRes = await _walletService.GetWalletSummaryAsync(CurrentUserId, ct);
                if (latestRes.IsSuccess && latestRes.Data != null)
                {
                    model.AvailableBalance = latestRes.Data.AvailableBalance;
                }
                return View(model);
            }

            TempData["Success"] = $"Withdrew EGP {res.Data.Transaction.Amount:N2} to {res.Data.Transaction.CardBrand} •••• {res.Data.Transaction.CardLast4}.";
            return RedirectToAction(nameof(Index));
        }
    }
}
