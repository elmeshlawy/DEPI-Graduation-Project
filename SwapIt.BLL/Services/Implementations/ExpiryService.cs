using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.DTOs;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class ExpiryService : IExpiryService
    {
        private readonly IUnitOfWork _uow;
        private readonly IOrderLifecycleService _lifecycleService;
        private readonly INotificationService _notificationService;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<ExpiryService> _logger;

        public ExpiryService(
            IUnitOfWork uow,
            IOrderLifecycleService lifecycleService,
            INotificationService notificationService,
            TimeProvider timeProvider,
            ILogger<ExpiryService> logger)
        {
            _uow = uow;
            _lifecycleService = lifecycleService;
            _notificationService = notificationService;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<ExpiryRunResult> ProcessExpirationsAsync(
            int proposalExpiryDays = 7,
            int swapConfirmationHours = 48,
            CancellationToken ct = default)
        {
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var proposalCutoff = nowUtc.AddDays(-proposalExpiryDays);
            var orderCutoff = nowUtc.AddHours(-swapConfirmationHours);

            var result = new ExpiryRunResult();

            // 1. Expire stale pending swap proposals
            var staleProposalIds = await _uow.SwapProposals.Query()
                .Where(p => p.Status == ProposalStatus.Pending && p.CreatedAt <= proposalCutoff)
                .Select(p => p.Id)
                .ToListAsync(ct);

            foreach (var proposalId in staleProposalIds)
            {
                try
                {
                    await _uow.BeginTransactionAsync(ct);

                    var proposal = await _uow.SwapProposals.Query(track: true)
                        .Include(p => p.TargetListing)
                        .FirstOrDefaultAsync(p => p.Id == proposalId, ct);

                    if (proposal != null && proposal.Status == ProposalStatus.Pending)
                    {
                        proposal.Status = ProposalStatus.Expired;
                        proposal.RespondedAt = nowUtc;

                        // Notify proposer that their proposal has expired
                        _notificationService.Create(
                            userId: proposal.ProposerId,
                            type: NotificationType.ProposalClosed,
                            title: "Swap Proposal Expired",
                            message: $"Your swap proposal for '{proposal.TargetListing?.Title ?? "the item"}' has expired after {proposalExpiryDays} days without an owner response.",
                            relatedEntityId: proposal.Id,
                            relatedEntityType: "SwapProposal");

                        await _uow.SaveChangesAsync(ct);
                        await _uow.CommitAsync(ct);
                        result.ExpiredProposalsCount++;
                    }
                    else
                    {
                        await _uow.RollbackAsync(ct);
                    }
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    await _uow.RollbackAsync(ct);
                    _logger.LogWarning(ex, "Concurrency conflict expiring proposal {ProposalId}. Skipping.", proposalId);
                }
                catch (Exception ex)
                {
                    await _uow.RollbackAsync(ct);
                    _logger.LogError(ex, "Error expiring proposal {ProposalId}. Skipping.", proposalId);
                }
            }

            // 2. Auto-cancel unconfirmed swap orders older than swapConfirmationHours
            var staleOrderIds = await _uow.Orders.Query()
                .Where(o => o.Type == OrderType.Swap && o.Status == OrderStatus.AwaitingConfirmation && o.CreatedAt <= orderCutoff)
                .Select(o => o.Id)
                .ToListAsync(ct);

            foreach (var orderId in staleOrderIds)
            {
                try
                {
                    var transitionResult = await _lifecycleService.TransitionStatusAsync(
                        orderId: orderId,
                        targetStatus: OrderStatus.Cancelled,
                        actorUserId: Guid.Empty,
                        actorRole: "System",
                        cancelReason: $"System auto-cancellation: Swap confirmation window ({swapConfirmationHours} hours) expired.",
                        ct: ct);

                    if (transitionResult.IsSuccess)
                    {
                        result.CancelledOrdersCount++;
                        _logger.LogInformation("System auto-cancelled expired swap order {OrderId}", orderId);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to auto-cancel swap order {OrderId}: {Error}", orderId, transitionResult.Message);
                    }
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    _logger.LogWarning(ex, "Concurrency conflict auto-cancelling swap order {OrderId}. Skipping.", orderId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error auto-cancelling swap order {OrderId}. Skipping.", orderId);
                }
            }

            return result;
        }
    }
}
