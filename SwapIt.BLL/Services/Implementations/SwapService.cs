using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.DTOs.Swap;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class SwapService : ISwapService
    {
        private readonly IUnitOfWork _uow;
        private readonly IFeeCalculator _feeCalculator;
        private readonly INotificationService _notificationService;
        private readonly TimeProvider _timeProvider;

        public SwapService(
            IUnitOfWork uow,
            IFeeCalculator feeCalculator,
            INotificationService notificationService,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _feeCalculator = feeCalculator;
            _notificationService = notificationService;
            _timeProvider = timeProvider;
        }

        public async Task<Result<ProposeSwapContextDto>> GetProposalContextAsync(Guid targetListingId, Guid proposerId, CancellationToken ct = default)
        {
            var targetListing = await _uow.Listings.Query()
                .Include(l => l.ListingImages)
                .Include(l => l.Owner)
                .Include(l => l.ListingAcceptedCategories)
                    .ThenInclude(c => c.Category)
                .FirstOrDefaultAsync(l => l.Id == targetListingId && !l.IsDeleted, ct);

            if (targetListing == null)
            {
                return Result.Fail<ProposeSwapContextDto>(ErrorCode.NotFound, "Target listing not found.");
            }

            if (!ListingAvailabilityRules.CanProposeSwap(targetListing, proposerId))
            {
                if (targetListing.OwnerId == proposerId)
                {
                    return Result.Fail<ProposeSwapContextDto>(ErrorCode.ValidationError, "You cannot propose a swap on your own listing.");
                }
                return Result.Fail<ProposeSwapContextDto>(ErrorCode.InvalidOperation, "This item is not available for swaps.");
            }

            if (await _uow.Orders.HasActiveOrderForListingAsync(targetListing.Id, ct))
            {
                return Result.Fail<ProposeSwapContextDto>(ErrorCode.InvalidOperation, "This item is not available for swaps.");
            }

            var targetAcceptedIds = targetListing.ListingAcceptedCategories.Select(c => c.CategoryId).ToList();
            var targetAcceptedNames = targetListing.ListingAcceptedCategories
                .Where(c => c.Category != null && !string.IsNullOrWhiteSpace(c.Category.Name))
                .Select(c => c.Category!.Name)
                .ToList();

            // Load proposer's active listings using the authenticated user's ID
            var myListings = await _uow.Listings.Query()
                .Where(l => l.OwnerId == proposerId && !l.IsDeleted && l.Status == ListingStatus.Active)
                .Include(l => l.ListingImages)
                .Include(l => l.Category)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync(ct);

            var selectableListings = new List<SelectableSwapListingDto>(myListings.Count);
            foreach (var l in myListings)
            {
                var (isEligible, reason) = ProposalValidator.CheckOfferedListingEligibility(targetListing, l, targetAcceptedIds);
                if (isEligible && await _uow.Orders.HasActiveOrderForListingAsync(l.Id, ct))
                {
                    isEligible = false;
                    reason = "Item currently has an open order.";
                }

                var cover = l.ListingImages.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();

                selectableListings.Add(new SelectableSwapListingDto
                {
                    Listing = new ListingCardDto
                    {
                        Id = l.Id,
                        Title = l.Title,
                        Price = l.Price,
                        ListingType = l.Type,
                        Status = l.Status,
                        Condition = l.Condition,
                        Governorate = l.Governorate,
                        CoverImagePath = cover,
                        CreatedAt = l.CreatedAt
                    },
                    IsEligible = isEligible,
                    IneligibleReason = reason
                });
            }

            var targetCover = targetListing.ListingImages.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();

            decimal ownerRating = 5.0m;
            if (targetListing.Owner != null)
            {
                var (avg, _) = await _uow.Reviews.GetUserRatingStatsAsync(targetListing.OwnerId, ct);
                ownerRating = avg > 0 ? avg : 5.0m;
            }

            var (targetDirection, targetAmount) = PriceDifferenceRules.Resolve(targetListing);

            var context = new ProposeSwapContextDto
            {
                TargetListingId = targetListing.Id,
                TargetListingTitle = targetListing.Title,
                TargetListingImagePath = targetCover,
                TargetCondition = targetListing.Condition,
                TargetGovernorate = targetListing.Governorate,
                TargetWantedDescription = targetListing.WantedDescription,
                TargetPriceDifferenceDirection = targetDirection,
                TargetCashTopUpRequested = targetAmount,
                TargetOwnerName = targetListing.Owner?.FullName ?? "Owner",
                TargetOwnerRating = ownerRating,
                TargetAcceptAnyCategory = targetListing.AcceptAnyCategory,
                TargetAcceptedCategoryIds = targetAcceptedIds,
                TargetAcceptedCategoryNames = targetAcceptedNames,
                MyActiveListings = selectableListings
            };

            return Result.Ok(context);
        }

        public async Task<Result<Guid>> ProposeSwapAsync(SubmitSwapProposalDto dto, Guid proposerId, CancellationToken ct = default)
        {
            var targetListing = await _uow.Listings.Query()
                .Include(l => l.ListingAcceptedCategories)
                .Include(l => l.Owner)
                .FirstOrDefaultAsync(l => l.Id == dto.TargetListingId && !l.IsDeleted, ct);

            if (targetListing == null)
            {
                return Result.Fail<Guid>(ErrorCode.NotFound, "Target listing not found.");
            }

            var offeredListing = await _uow.Listings.Query()
                .FirstOrDefaultAsync(l => l.Id == dto.OfferedListingId && !l.IsDeleted, ct);

            if (offeredListing == null)
            {
                return Result.Fail<Guid>(ErrorCode.NotFound, "Offered listing not found.");
            }

            var targetAcceptedIds = targetListing.ListingAcceptedCategories.Select(c => c.CategoryId).ToList();
            var validation = ProposalValidator.Validate(targetListing, offeredListing, proposerId, dto.CashTopUpOffered, dto.PriceDifferenceDirection, targetAcceptedIds);
            if (!validation.IsSuccess)
            {
                return Result.Fail<Guid>(validation.ErrorCode, validation.Message);
            }

            if (await _uow.Orders.HasActiveOrderForListingAsync(targetListing.Id, ct) ||
                await _uow.Orders.HasActiveOrderForListingAsync(offeredListing.Id, ct))
            {
                return Result.Fail<Guid>(ErrorCode.InvalidOperation, "One or both items currently have an open order and cannot be proposed.");
            }

            // Check if there is already an active pending proposal with these two items
            var alreadyPending = await _uow.SwapProposals.HasPendingProposalAsync(dto.TargetListingId, dto.OfferedListingId, ct);
            if (alreadyPending)
            {
                return Result.Fail<Guid>(ErrorCode.Conflict, "A pending proposal for this item already exists.");
            }

            var (effectiveDirection, effectiveAmount) = PriceDifferenceRules.Resolve(dto.PriceDifferenceDirection, dto.CashTopUpOffered);
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var proposal = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = dto.TargetListingId,
                OfferedListingId = dto.OfferedListingId,
                ProposerId = proposerId,
                CashTopUpAtProposal = effectiveAmount,
                PriceDifferenceDirection = effectiveDirection,
                Message = dto.Message?.Trim(),
                Status = ProposalStatus.Pending,
                CreatedAt = nowUtc
            };

            await _uow.SwapProposals.AddAsync(proposal, ct);

            // Notify target listing owner
            _notificationService.Create(
                targetListing.OwnerId,
                NotificationType.ProposalReceived,
                $"New Swap Proposal: {targetListing.Title}",
                $"Someone offered '{offeredListing.Title}' in exchange for your item.",
                NotificationLinks.ResolveUrl(NotificationType.ProposalReceived, "SwapProposal", proposal.Id),
                proposal.Id,
                "SwapProposal");

            await _uow.SaveChangesAsync(ct);
            return Result.Ok(proposal.Id);
        }

        public async Task<Result<SwapProposalsSummaryDto>> GetProposalsSummaryAsync(Guid userId, CancellationToken ct = default)
        {
            var received = await _uow.SwapProposals.GetReceivedProposalsAsync(userId, ct);
            var sent = await _uow.SwapProposals.GetSentProposalsAsync(userId, ct);

            var receivedDtos = received.Select(p =>
            {
                var offeredCover = p.OfferedListing?.ListingImages?.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();
                var targetCover = p.TargetListing?.ListingImages?.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();
                var (direction, amount) = PriceDifferenceRules.Resolve(p);

                return new SwapProposalItemDto
                {
                    ProposalId = p.Id,
                    Status = p.Status,
                    Message = p.Message,
                    PriceDifferenceDirection = direction,
                    CashTopUp = amount,
                    CreatedAt = p.CreatedAt,
                    RespondedAt = p.RespondedAt,
                    ResponseReason = p.ResponseReason,

                    OfferedListingId = p.OfferedListingId,
                    OfferedTitle = p.OfferedListing?.Title ?? string.Empty,
                    OfferedImagePath = offeredCover,
                    OfferedCondition = p.OfferedListing?.Condition ?? ItemCondition.Good,

                    TargetListingId = p.TargetListingId,
                    TargetTitle = p.TargetListing?.Title ?? string.Empty,
                    TargetImagePath = targetCover,

                    OtherUserName = p.Proposer?.FullName ?? "Proposer",
                    OtherUserRating = 5.0m,
                    OtherUserGovernorate = p.OfferedListing?.Governorate ?? string.Empty
                };
            }).ToList();

            var sentDtos = sent.Select(p =>
            {
                var offeredCover = p.OfferedListing?.ListingImages?.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();
                var targetCover = p.TargetListing?.ListingImages?.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();
                var (direction, amount) = PriceDifferenceRules.Resolve(p);

                return new SwapProposalItemDto
                {
                    ProposalId = p.Id,
                    Status = p.Status,
                    Message = p.Message,
                    PriceDifferenceDirection = direction,
                    CashTopUp = amount,
                    CreatedAt = p.CreatedAt,
                    RespondedAt = p.RespondedAt,
                    ResponseReason = p.ResponseReason,

                    OfferedListingId = p.OfferedListingId,
                    OfferedTitle = p.OfferedListing?.Title ?? string.Empty,
                    OfferedImagePath = offeredCover,
                    OfferedCondition = p.OfferedListing?.Condition ?? ItemCondition.Good,

                    TargetListingId = p.TargetListingId,
                    TargetTitle = p.TargetListing?.Title ?? string.Empty,
                    TargetImagePath = targetCover,

                    OtherUserName = p.TargetListing?.Owner?.FullName ?? "Owner",
                    OtherUserRating = 5.0m,
                    OtherUserGovernorate = p.TargetListing?.Governorate ?? string.Empty
                };
            }).ToList();

            var summary = new SwapProposalsSummaryDto
            {
                ReceivedProposals = receivedDtos,
                SentProposals = sentDtos,
                ReceivedCount = receivedDtos.Count(p => p.Status == ProposalStatus.Pending),
                SentCount = sentDtos.Count(p => p.Status == ProposalStatus.Pending)
            };

            return Result.Ok(summary);
        }

        public async Task<Result<SwapProposalDetailsDto>> GetProposalDetailsAsync(Guid proposalId, Guid userId, CancellationToken ct = default)
        {
            var proposal = await _uow.SwapProposals.Query()
                .Include(p => p.TargetListing)
                    .ThenInclude(l => l!.ListingImages)
                .Include(p => p.TargetListing)
                    .ThenInclude(l => l!.Owner)
                .Include(p => p.OfferedListing)
                    .ThenInclude(l => l!.ListingImages)
                .Include(p => p.Proposer)
                .FirstOrDefaultAsync(p => p.Id == proposalId, ct);

            if (proposal == null || proposal.TargetListing == null || proposal.OfferedListing == null)
            {
                return Result.Fail<SwapProposalDetailsDto>(ErrorCode.NotFound, "Swap proposal not found.");
            }

            var isOwner = proposal.TargetListing.OwnerId == userId;
            var isProposer = proposal.ProposerId == userId;
            if (!isOwner && !isProposer)
            {
                return Result.Fail<SwapProposalDetailsDto>(ErrorCode.NotFound, "Swap proposal not found.");
            }

            var linkedOrderId = await _uow.Orders.Query()
                .Where(o => o.SwapProposalId == proposal.Id)
                .Select(o => (Guid?)o.Id)
                .FirstOrDefaultAsync(ct);

            var otherUserId = isOwner ? proposal.ProposerId : proposal.TargetListing.OwnerId;
            var otherUserName = isOwner
                ? (proposal.Proposer?.FullName ?? "Proposer")
                : (proposal.TargetListing.Owner?.FullName ?? "Owner");
            var otherGovernorate = isOwner
                ? proposal.OfferedListing.Governorate
                : proposal.TargetListing.Governorate;

            var (avgRating, _) = await _uow.Reviews.GetUserRatingStatsAsync(otherUserId, ct);
            var (direction, amount) = PriceDifferenceRules.Resolve(proposal);

            var targetCover = proposal.TargetListing.ListingImages.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();
            var offeredCover = proposal.OfferedListing.ListingImages.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();

            return Result.Ok(new SwapProposalDetailsDto
            {
                ProposalId = proposal.Id,
                OrderId = linkedOrderId,
                Status = proposal.Status,
                MyRole = isOwner ? PartyRole.Owner : PartyRole.Proposer,
                Message = proposal.Message,
                ResponseReason = proposal.ResponseReason,
                CreatedAt = proposal.CreatedAt,
                RespondedAt = proposal.RespondedAt,
                TargetListingId = proposal.TargetListingId,
                TargetTitle = proposal.TargetListing.Title,
                TargetImagePath = targetCover,
                TargetCondition = proposal.TargetListing.Condition,
                TargetGovernorate = proposal.TargetListing.Governorate,
                OfferedListingId = proposal.OfferedListingId,
                OfferedTitle = proposal.OfferedListing.Title,
                OfferedImagePath = offeredCover,
                OfferedCondition = proposal.OfferedListing.Condition,
                OfferedGovernorate = proposal.OfferedListing.Governorate,
                PriceDifferenceDirection = direction,
                CashTopUp = amount,
                OtherUserName = otherUserName,
                OtherUserRating = avgRating > 0 ? avgRating : 5.0m,
                OtherUserGovernorate = otherGovernorate
            });
        }

        public async Task<Result<Guid>> AcceptProposalAsync(Guid proposalId, Guid ownerId, CancellationToken ct = default)
        {
            var hasAmbientTx = _uow.HasActiveTransaction;
            if (!hasAmbientTx)
            {
                await _uow.BeginTransactionAsync(ct);
            }

            try
            {
                var proposal = await _uow.SwapProposals.Query(track: true)
                    .Include(p => p.TargetListing)
                        .ThenInclude(l => l!.ListingAcceptedCategories)
                    .Include(p => p.OfferedListing)
                    .Include(p => p.Proposer)
                    .FirstOrDefaultAsync(p => p.Id == proposalId, ct);

                if (proposal == null)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail<Guid>(ErrorCode.NotFound, "Swap proposal not found.");
                }

                // IDOR Protection: Only the target listing owner can accept
                if (proposal.TargetListing == null || proposal.TargetListing.OwnerId != ownerId)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail<Guid>(ErrorCode.NotFound, "Swap proposal not found.");
                }

                if (proposal.Status != ProposalStatus.Pending)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail<Guid>(ErrorCode.InvalidOperation, $"Cannot accept a proposal in '{proposal.Status}' status.");
                }

                var target = proposal.TargetListing;
                var offered = proposal.OfferedListing;

                if (target.Status != ListingStatus.Active || target.IsDeleted ||
                    offered == null || offered.Status != ListingStatus.Active || offered.IsDeleted)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail<Guid>(ErrorCode.InvalidOperation, "One or both items are no longer available for swapping.");
                }

                if (await _uow.Orders.HasActiveOrderForListingAsync(target.Id, ct) ||
                    await _uow.Orders.HasActiveOrderForListingAsync(offered.Id, ct))
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail<Guid>(ErrorCode.InvalidOperation, "One or both items are already reserved in another open order.");
                }

                var targetAcceptedIds = target.ListingAcceptedCategories.Select(c => c.CategoryId).ToList();
                var (proposalDirection, proposalAmount) = PriceDifferenceRules.Resolve(proposal);
                var revalidation = ProposalValidator.Validate(target, offered, proposal.ProposerId, proposalAmount, proposalDirection, targetAcceptedIds);
                if (!revalidation.IsSuccess)
                {
                    if (!hasAmbientTx) await _uow.RollbackAsync(ct);
                    return Result.Fail<Guid>(revalidation.ErrorCode, revalidation.Message);
                }

                var feeSettings = await _uow.Settings.GetFeeSettingsAsync(ct);
                var swapFees = _feeCalculator.CalculateSwap(proposalAmount, proposalDirection, feeSettings);

                var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
                proposal.Status = ProposalStatus.Accepted;
                proposal.RespondedAt = nowUtc;

                // Reserve both listings
                target.Status = ListingStatus.Reserved;
                offered.Status = ListingStatus.Reserved;

                var orderId = Guid.NewGuid();
                var orderNumber = OrderNumberGenerator.Generate(_timeProvider);

                var order = new Order
                {
                    Id = orderId,
                    OrderNumber = orderNumber,
                    Type = OrderType.Swap,
                    Status = OrderStatus.AwaitingConfirmation,
                    PaymentMethod = PaymentMethod.Wallet,
                    PaymentStatus = PaymentStatus.Unpaid,
                    SwapProposalId = proposal.Id,

                    CashTopUp = swapFees.CashTopUp,
                    PriceDifferenceDirection = proposalDirection,
                    ItemPrice = null,
                    CommissionPercent = null,
                    CommissionAmount = null,
                    ShippingFee = 0m, // Shipping is included in the fixed swap platform fee
                    TotalAmount = swapFees.Proposer.AmountToPay + swapFees.Owner.AmountToPay,

                    CreatedAt = nowUtc
                };

                // OrderItems (both items in the swap)
                var targetItem = new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    ListingId = target.Id,
                    TitleSnapshot = target.Title,
                    PriceSnapshot = target.Price,
                    FromUserId = target.OwnerId,
                    ToUserId = proposal.ProposerId,
                    IsActive = true
                };
                order.OrderItems.Add(targetItem);

                var offeredItem = new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    ListingId = offered.Id,
                    TitleSnapshot = offered.Title,
                    PriceSnapshot = offered.Price,
                    FromUserId = proposal.ProposerId,
                    ToUserId = target.OwnerId,
                    IsActive = true
                };
                order.OrderItems.Add(offeredItem);

                // OrderParties (Owner and Proposer)
                var ownerParty = new OrderParty
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    UserId = ownerId,
                    Role = PartyRole.Owner,
                    PlatformFee = swapFees.Owner.PlatformFee,
                    ShippingFee = 0m,
                    AmountToPay = swapFees.Owner.AmountToPay,
                    AmountToReceive = swapFees.Owner.AmountToReceive,
                    Governorate = target.Governorate,
                    DetailsConfirmed = false,
                    ReceiptConfirmed = false
                };
                order.OrderParties.Add(ownerParty);

                var proposerParty = new OrderParty
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    UserId = proposal.ProposerId,
                    Role = PartyRole.Proposer,
                    PlatformFee = swapFees.Proposer.PlatformFee,
                    ShippingFee = 0m,
                    AmountToPay = swapFees.Proposer.AmountToPay,
                    AmountToReceive = swapFees.Proposer.AmountToReceive,
                    Governorate = offered.Governorate,
                    DetailsConfirmed = false,
                    ReceiptConfirmed = false
                };
                order.OrderParties.Add(proposerParty);

                // Initial status history
                var history = new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    FromStatus = null,
                    ToStatus = OrderStatus.AwaitingConfirmation,
                    Note = "Swap proposal accepted. Awaiting mutual confirmation of delivery addresses and payment methods.",
                    ChangedByUserId = ownerId,
                    ChangedAt = nowUtc
                };
                order.OrderStatusHistories.Add(history);

                // Close other pending proposals involving either listing
                var competingProposals = await _uow.SwapProposals.Query(track: true)
                    .Where(p => p.Id != proposal.Id &&
                                p.Status == ProposalStatus.Pending &&
                                (p.TargetListingId == target.Id || p.TargetListingId == offered.Id ||
                                 p.OfferedListingId == target.Id || p.OfferedListingId == offered.Id))
                    .ToListAsync(ct);

                foreach (var comp in competingProposals)
                {
                    comp.Status = ProposalStatus.Closed;
                    comp.ResponseReason = "Listing was swapped in another deal.";
                    comp.RespondedAt = nowUtc;

                    _notificationService.Create(
                        comp.ProposerId,
                        NotificationType.ProposalClosed,
                        "Proposal Closed",
                        "Your swap proposal has been closed because one of the items was swapped in another deal.",
                        NotificationLinks.ResolveUrl(NotificationType.ProposalClosed, "SwapProposal", comp.Id),
                        comp.Id,
                        "SwapProposal");
                }

                // Notification for Proposer
                _notificationService.Create(
                    proposal.ProposerId,
                    NotificationType.ProposalAccepted,
                    $"Swap Proposal Accepted: {target.Title}",
                    $"Owner accepted your swap proposal! Please confirm your delivery details for order #{orderNumber}.",
                    NotificationLinks.ResolveUrl(NotificationType.ProposalAccepted, "SwapOrder", orderId),
                    orderId,
                    "SwapOrder");

                await _uow.Orders.AddAsync(order, ct);
                await _uow.SaveChangesAsync(ct);

                if (!hasAmbientTx)
                {
                    await _uow.CommitAsync(ct);
                }

                return Result.Ok(order.Id);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                return Result.Fail<Guid>(ErrorCode.Conflict, "One of the listings was modified concurrently. Please refresh.");
            }
            catch
            {
                if (!hasAmbientTx)
                {
                    await _uow.RollbackAsync(ct);
                }
                throw;
            }
        }

        public async Task<Result> RejectProposalAsync(Guid proposalId, Guid ownerId, string? reason, CancellationToken ct = default)
        {
            var proposal = await _uow.SwapProposals.Query(track: true)
                .Include(p => p.TargetListing)
                .FirstOrDefaultAsync(p => p.Id == proposalId, ct);

            if (proposal == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Proposal not found.");
            }

            // IDOR Protection: Target listing owner only
            if (proposal.TargetListing == null || proposal.TargetListing.OwnerId != ownerId)
            {
                return Result.Fail(ErrorCode.NotFound, "Proposal not found.");
            }

            if (proposal.Status != ProposalStatus.Pending)
            {
                return Result.Fail(ErrorCode.InvalidOperation, $"Cannot reject a proposal in '{proposal.Status}' status.");
            }

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            proposal.Status = ProposalStatus.Rejected;
            proposal.ResponseReason = reason?.Trim();
            proposal.RespondedAt = nowUtc;

            _notificationService.Create(
                proposal.ProposerId,
                NotificationType.ProposalRejected,
                "Swap Proposal Declined",
                $"The owner declined your swap proposal for '{proposal.TargetListing.Title}'.",
                NotificationLinks.ResolveUrl(NotificationType.ProposalRejected, "SwapProposal", proposal.Id),
                proposal.Id,
                "SwapProposal");

            return await SaveProposalResponseAsync(ct);
        }

        public async Task<Result> CancelProposalAsync(Guid proposalId, Guid proposerId, CancellationToken ct = default)
        {
            var proposal = await _uow.SwapProposals.Query(track: true)
                .Include(p => p.TargetListing)
                .FirstOrDefaultAsync(p => p.Id == proposalId, ct);

            if (proposal == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Proposal not found.");
            }

            // IDOR Protection: Proposer only
            if (proposal.ProposerId != proposerId)
            {
                return Result.Fail(ErrorCode.NotFound, "Proposal not found.");
            }

            if (proposal.Status != ProposalStatus.Pending)
            {
                return Result.Fail(ErrorCode.InvalidOperation, $"Cannot cancel a proposal in '{proposal.Status}' status.");
            }

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            proposal.Status = ProposalStatus.Cancelled;
            proposal.RespondedAt = nowUtc;

            if (proposal.TargetListing != null)
            {
                _notificationService.Create(
                    proposal.TargetListing.OwnerId,
                    NotificationType.ProposalCancelled,
                    "Swap Proposal Withdrawn",
                    $"The proposer has withdrawn their swap proposal for '{proposal.TargetListing.Title}'.",
                    NotificationLinks.ResolveUrl(NotificationType.ProposalCancelled, "SwapProposal", proposal.Id),
                    proposal.Id,
                    "SwapProposal");
            }

            return await SaveProposalResponseAsync(ct);
        }
        private async Task<Result> SaveProposalResponseAsync(CancellationToken ct)
        {
            try
            {
                await _uow.SaveChangesAsync(ct);
                return Result.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result.Fail(ErrorCode.Conflict, "The proposal has changed. Refresh to see its current status.");
            }
        }
    }
}
