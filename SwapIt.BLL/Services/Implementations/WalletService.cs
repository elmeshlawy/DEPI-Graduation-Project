using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Wallet;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class WalletService : IWalletService
    {
        private const decimal MaxSingleTransactionAmount = 1_000_000m;

        private readonly IUnitOfWork _uow;
        private readonly TimeProvider _timeProvider;

        public WalletService(IUnitOfWork uow, TimeProvider timeProvider)
        {
            _uow = uow;
            _timeProvider = timeProvider;
        }

        public async Task<Wallet> EnsureWalletAsync(Guid userId, CancellationToken ct = default)
        {
            var existing = await _uow.Wallets.GetByUserIdAsync(userId, track: true, ct);
            if (existing != null)
                return existing;

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var wallet = new Wallet
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Balance = 0m,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };

            try
            {
                await _uow.Wallets.AddAsync(wallet, ct);
                await _uow.SaveChangesAsync(ct);
                return wallet;
            }
            catch (DbUpdateException)
            {
                // Concurrent creation for the same UserId: reload existing row
                var reloaded = await _uow.Wallets.GetByUserIdAsync(userId, track: true, ct);
                if (reloaded != null)
                    return reloaded;
                throw;
            }
        }

        public async Task<Result<WalletSummaryDto>> GetWalletSummaryAsync(Guid userId, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
                return Result.Fail<WalletSummaryDto>(ErrorCode.Unauthorized, "Authentication required.");

            var wallet = await EnsureWalletAsync(userId, ct);
            var transactions = await _uow.Wallets.GetTransactionsByWalletIdAsync(wallet.Id, max: 100, ct);

            var summary = new WalletSummaryDto
            {
                WalletId = wallet.Id,
                AvailableBalance = wallet.Balance,
                Transactions = transactions.Select(MapTransaction).ToList()
            };

            return Result.Ok(summary);
        }

        public async Task<Result<WalletOperationResultDto>> TopUpFromCardAsync(Guid userId, WalletCardOperationDto dto, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
                return Result.Fail<WalletOperationResultDto>(ErrorCode.Unauthorized, "Authentication required.");

            var amount = Math.Round(dto.Amount, 2, MidpointRounding.AwayFromZero);
            if (amount <= 0m || amount > MaxSingleTransactionAmount)
            {
                return Result.Fail<WalletOperationResultDto>(
                    ErrorCode.ValidationError,
                    $"Top-up amount must be greater than 0 and at most EGP {MaxSingleTransactionAmount:N2}.");
            }

            var card = TestCardCatalog.FindById(dto.TestCardId);
            if (card == null)
            {
                return Result.Fail<WalletOperationResultDto>(ErrorCode.ValidationError, "Please select a valid test card.");
            }

            var idempotencyKey = string.IsNullOrWhiteSpace(dto.IdempotencyKey)
                ? null
                : dto.IdempotencyKey.Trim();

            var hasAmbientTx = _uow.HasActiveTransaction;
            if (!hasAmbientTx)
            {
                await _uow.BeginTransactionAsync(ct);
            }

            try
            {
                var wallet = await EnsureWalletForUpdateAsync(userId, ct);

                if (idempotencyKey != null)
                {
                    var existing = await _uow.Wallets.GetByIdempotencyKeyAsync(wallet.Id, idempotencyKey, ct);
                    if (existing != null)
                    {
                        if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                        return BuildIdempotentResult(existing, wallet.Balance, "The simulated card charge was declined. Your wallet balance remains unchanged.");
                    }
                }

                var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
                var reference = GenerateReference("TOP");

                if (!card.ChargeSucceeds)
                {
                    var declinedReason = card.FailureReason ?? "The simulated card charge was declined.";
                    var declinedTx = new WalletTransaction
                    {
                        Id = Guid.NewGuid(),
                        WalletId = wallet.Id,
                        Type = WalletTransactionType.TopUp,
                        Status = WalletTransactionStatus.Declined,
                        Amount = amount,
                        BalanceAfter = wallet.Balance,
                        Reference = reference,
                        IdempotencyKey = idempotencyKey,
                        CardBrand = card.Brand,
                        CardLast4 = card.Last4,
                        Description = declinedReason,
                        CreatedAt = nowUtc
                    };

                    await _uow.Wallets.AddTransactionAsync(declinedTx, ct);
                    await _uow.SaveChangesAsync(ct);
                    if (!hasAmbientTx) await _uow.CommitAsync(ct);

                    return Result.Fail<WalletOperationResultDto>(ErrorCode.InvalidOperation, $"{declinedReason} Your wallet balance remains unchanged.");
                }

                wallet.Balance = Math.Round(wallet.Balance + amount, 2, MidpointRounding.AwayFromZero);
                wallet.UpdatedAt = nowUtc;

                var tx = new WalletTransaction
                {
                    Id = Guid.NewGuid(),
                    WalletId = wallet.Id,
                    Type = WalletTransactionType.TopUp,
                    Status = WalletTransactionStatus.Succeeded,
                    Amount = amount,
                    BalanceAfter = wallet.Balance,
                    Reference = reference,
                    IdempotencyKey = idempotencyKey,
                    CardBrand = card.Brand,
                    CardLast4 = card.Last4,
                    Description = $"Top-up via {card.Brand} •••• {card.Last4}",
                    CreatedAt = nowUtc
                };

                await _uow.Wallets.AddTransactionAsync(tx, ct);
                await _uow.SaveChangesAsync(ct);
                if (!hasAmbientTx) await _uow.CommitAsync(ct);

                return Result.Ok(new WalletOperationResultDto
                {
                    NewBalance = wallet.Balance,
                    Transaction = MapTransaction(tx)
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                return Result.Fail<WalletOperationResultDto>(ErrorCode.Conflict, "Your wallet balance changed concurrently. Please try again.");
            }
            catch (DbUpdateException) when (idempotencyKey != null)
            {
                if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                var wallet = await _uow.Wallets.GetByUserIdAsync(userId, track: false, ct);
                if (wallet != null)
                {
                    var existing = await _uow.Wallets.GetByIdempotencyKeyAsync(wallet.Id, idempotencyKey, ct);
                    if (existing != null)
                    {
                        return BuildIdempotentResult(existing, wallet.Balance, "The simulated card charge was declined. Your wallet balance remains unchanged.");
                    }
                }
                throw;
            }
            catch
            {
                if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                throw;
            }
        }

        public async Task<Result<WalletOperationResultDto>> WithdrawToCardAsync(Guid userId, WalletCardOperationDto dto, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
                return Result.Fail<WalletOperationResultDto>(ErrorCode.Unauthorized, "Authentication required.");

            var amount = Math.Round(dto.Amount, 2, MidpointRounding.AwayFromZero);
            if (amount <= 0m || amount > MaxSingleTransactionAmount)
            {
                return Result.Fail<WalletOperationResultDto>(
                    ErrorCode.ValidationError,
                    $"Withdrawal amount must be greater than 0 and at most EGP {MaxSingleTransactionAmount:N2}.");
            }

            var card = TestCardCatalog.FindById(dto.TestCardId);
            if (card == null)
            {
                return Result.Fail<WalletOperationResultDto>(ErrorCode.ValidationError, "Please select a valid test card.");
            }

            var idempotencyKey = string.IsNullOrWhiteSpace(dto.IdempotencyKey)
                ? null
                : dto.IdempotencyKey.Trim();

            var hasAmbientTx = _uow.HasActiveTransaction;
            if (!hasAmbientTx)
            {
                await _uow.BeginTransactionAsync(ct);
            }

            try
            {
                var wallet = await EnsureWalletForUpdateAsync(userId, ct);

                if (idempotencyKey != null)
                {
                    var existing = await _uow.Wallets.GetByIdempotencyKeyAsync(wallet.Id, idempotencyKey, ct);
                    if (existing != null)
                    {
                        if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                        return BuildIdempotentResult(existing, wallet.Balance, "The simulated payout failed. Your wallet balance remains unchanged.");
                    }
                }

                if (wallet.Balance < amount)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail<WalletOperationResultDto>(
                        ErrorCode.ValidationError,
                        $"Insufficient wallet balance. Available funds: EGP {wallet.Balance:N2}.");
                }

                var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
                var reference = GenerateReference("WDR");

                if (!card.PayoutSucceeds)
                {
                    var failedReason = card.FailureReason ?? "The simulated payout failed.";
                    var failedTx = new WalletTransaction
                    {
                        Id = Guid.NewGuid(),
                        WalletId = wallet.Id,
                        Type = WalletTransactionType.Withdrawal,
                        Status = WalletTransactionStatus.Failed,
                        Amount = amount,
                        BalanceAfter = wallet.Balance,
                        Reference = reference,
                        IdempotencyKey = idempotencyKey,
                        CardBrand = card.Brand,
                        CardLast4 = card.Last4,
                        Description = failedReason,
                        CreatedAt = nowUtc
                    };

                    await _uow.Wallets.AddTransactionAsync(failedTx, ct);
                    await _uow.SaveChangesAsync(ct);
                    if (!hasAmbientTx) await _uow.CommitAsync(ct);

                    return Result.Fail<WalletOperationResultDto>(ErrorCode.InvalidOperation, $"{failedReason} Your wallet balance remains unchanged.");
                }

                wallet.Balance = Math.Round(wallet.Balance - amount, 2, MidpointRounding.AwayFromZero);
                wallet.UpdatedAt = nowUtc;

                var tx = new WalletTransaction
                {
                    Id = Guid.NewGuid(),
                    WalletId = wallet.Id,
                    Type = WalletTransactionType.Withdrawal,
                    Status = WalletTransactionStatus.Succeeded,
                    Amount = amount,
                    BalanceAfter = wallet.Balance,
                    Reference = reference,
                    IdempotencyKey = idempotencyKey,
                    CardBrand = card.Brand,
                    CardLast4 = card.Last4,
                    Description = $"Withdrawal to {card.Brand} •••• {card.Last4}",
                    CreatedAt = nowUtc
                };

                await _uow.Wallets.AddTransactionAsync(tx, ct);
                await _uow.SaveChangesAsync(ct);
                if (!hasAmbientTx) await _uow.CommitAsync(ct);

                return Result.Ok(new WalletOperationResultDto
                {
                    NewBalance = wallet.Balance,
                    Transaction = MapTransaction(tx)
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                return Result.Fail<WalletOperationResultDto>(ErrorCode.Conflict, "Your wallet balance changed while processing this withdrawal. Please try again.");
            }
            catch (DbUpdateException) when (idempotencyKey != null)
            {
                if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                var wallet = await _uow.Wallets.GetByUserIdAsync(userId, track: false, ct);
                if (wallet != null)
                {
                    var existing = await _uow.Wallets.GetByIdempotencyKeyAsync(wallet.Id, idempotencyKey, ct);
                    if (existing != null)
                    {
                        return BuildIdempotentResult(existing, wallet.Balance, "The simulated payout failed. Your wallet balance remains unchanged.");
                    }
                }
                throw;
            }
            catch
            {
                if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                throw;
            }
        }

        private async Task<Wallet> EnsureWalletForUpdateAsync(Guid userId, CancellationToken ct)
        {
            var wallet = await _uow.Wallets.GetByUserIdAsync(userId, track: true, ct);
            if (wallet != null)
                return wallet;

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            wallet = new Wallet
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Balance = 0m,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };
            await _uow.Wallets.AddAsync(wallet, ct);
            return wallet;
        }

        private static Result<WalletOperationResultDto> BuildIdempotentResult(
            WalletTransaction existing,
            decimal currentBalance,
            string fallbackFailureMessage)
        {
            if (existing.Status == WalletTransactionStatus.Succeeded)
            {
                return Result.Ok(new WalletOperationResultDto
                {
                    NewBalance = currentBalance,
                    Transaction = MapTransaction(existing)
                });
            }

            return Result.Fail<WalletOperationResultDto>(
                ErrorCode.InvalidOperation,
                existing.Description ?? fallbackFailureMessage);
        }

        private string GenerateReference(string prefix)
        {
            var stamp = _timeProvider.GetUtcNow().UtcDateTime.ToString("yyyyMMdd");
            var suffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
            return $"WLT-{prefix}-{stamp}-{suffix}";
        }

        private static WalletTransactionDto MapTransaction(WalletTransaction t) => new()
        {
            Id = t.Id,
            Type = t.Type,
            Status = t.Status,
            Amount = t.Amount,
            BalanceAfter = t.BalanceAfter,
            Reference = t.Reference,
            OrderId = t.OrderId,
            OrderNumber = t.Order?.OrderNumber,
            OrderType = t.Order?.Type,
            CardBrand = t.CardBrand,
            CardLast4 = t.CardLast4,
            Description = t.Description,
            CreatedAt = t.CreatedAt
        };
    }
}
