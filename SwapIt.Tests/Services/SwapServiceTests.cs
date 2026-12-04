using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Swap;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Implementations;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using SwapIt.Tests.Fakes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace SwapIt.Tests.Services
{
    public class SwapServiceTests
    {
        private static AppDbContext CreateQueryOnlyDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=SwapIt_QueryTranslationTest;Trusted_Connection=True;")
                .Options;
            return new AppDbContext(options);
        }

        [Fact]
        public void EfCoreQuery_IncludeAcceptedCategories_ThrowsInvalidOperationException()
        {
            using var db = CreateQueryOnlyDbContext();
            var targetId = Guid.NewGuid();

            Assert.Throws<InvalidOperationException>(() =>
                db.Listings
                    .Include(l => l.ListingImages)
                    .Include(l => l.Owner)
                    .Include(l => l.AcceptedCategories)
                    .Where(l => l.Id == targetId && !l.IsDeleted)
                    .ToQueryString());
        }

        [Fact]
        public void EfCoreQuery_SwapServiceListingIncludes_TranslateCleanlyToSql()
        {
            using var db = CreateQueryOnlyDbContext();
            var targetId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();

            // Query shape from SwapService.GetProposalContextAsync (target listing)
            var contextSql = db.Listings.AsNoTracking()
                .Include(l => l.ListingImages)
                .Include(l => l.Owner)
                .Include(l => l.ListingAcceptedCategories)
                .Where(l => l.Id == targetId && !l.IsDeleted)
                .ToQueryString();

            Assert.Contains("ListingAcceptedCategories", contextSql, StringComparison.Ordinal);

            // Query shape from SwapService.GetProposalContextAsync (proposer active listings)
            var myListingsSql = db.Listings.AsNoTracking()
                .Where(l => l.OwnerId == proposerId && !l.IsDeleted && l.Status == ListingStatus.Active)
                .Include(l => l.ListingImages)
                .Include(l => l.Category)
                .OrderByDescending(l => l.CreatedAt)
                .ToQueryString();

            Assert.Contains("Listings", myListingsSql, StringComparison.Ordinal);

            // Query shape from SwapService.ProposeSwapAsync
            var proposeSql = db.Listings.AsNoTracking()
                .Include(l => l.ListingAcceptedCategories)
                .Include(l => l.Owner)
                .Where(l => l.Id == targetId && !l.IsDeleted)
                .ToQueryString();

            Assert.Contains("ListingAcceptedCategories", proposeSql, StringComparison.Ordinal);
        }

        [Fact]
        public void EfCoreQuery_SwapProposalQueries_TranslateCleanlyToSql()
        {
            using var db = CreateQueryOnlyDbContext();
            var userId = Guid.NewGuid();
            var proposalId = Guid.NewGuid();

            var acceptSql = db.SwapProposals
                .Include(p => p.TargetListing)
                .Include(p => p.OfferedListing)
                .Include(p => p.Proposer)
                .Where(p => p.Id == proposalId)
                .ToQueryString();

            Assert.Contains("SwapProposals", acceptSql, StringComparison.Ordinal);

            var receivedSql = db.SwapProposals.AsNoTracking()
                .Where(p => p.TargetListing != null && p.TargetListing.OwnerId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Include(p => p.TargetListing)
                    .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                .Include(p => p.OfferedListing)
                    .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                .Include(p => p.Proposer)
                .ToQueryString();

            Assert.Contains("SwapProposals", receivedSql, StringComparison.Ordinal);

            var sentSql = db.SwapProposals.AsNoTracking()
                .Where(p => p.ProposerId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Include(p => p.TargetListing)
                    .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                .Include(p => p.TargetListing)
                    .ThenInclude(l => l!.Owner)
                .Include(p => p.OfferedListing)
                    .ThenInclude(l => l!.ListingImages.OrderBy(i => i.SortOrder))
                .ToQueryString();

            Assert.Contains("SwapProposals", sentSql, StringComparison.Ordinal);
        }

        [Fact]
        public async Task GetProposalContextAsync_FiltersAcceptedCategories_AndMarksEligibility()
        {
            var uow = new FakeUnitOfWork();
            var service = CreateSwapService(uow);

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var allowedCategoryId = Guid.NewGuid();
            var disallowedCategoryId = Guid.NewGuid();

            var targetListing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Owner = new ApplicationUser { Id = ownerId, FullName = "Target Owner" },
                CategoryId = Guid.NewGuid(),
                Title = "Mechanical Keyboard",
                Condition = ItemCondition.LikeNew,
                Governorate = "Cairo",
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active,
                AcceptAnyCategory = false,
                ListingImages = new List<ListingImage>
                {
                    new() { Id = Guid.NewGuid(), ImagePath = "/img/target.jpg", IsCover = true, SortOrder = 1 }
                },
                ListingAcceptedCategories = new List<ListingAcceptedCategory>
                {
                    new() { CategoryId = allowedCategoryId }
                }
            };

            var eligibleOffered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                CategoryId = allowedCategoryId,
                Title = "Gaming Mouse",
                Condition = ItemCondition.Good,
                Governorate = "Giza",
                ListingType = ListingType.Both,
                Status = ListingStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            var wrongCategoryOffered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                CategoryId = disallowedCategoryId,
                Title = "Tennis Racket",
                Condition = ItemCondition.Good,
                Governorate = "Giza",
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active,
                CreatedAt = DateTime.UtcNow.AddMinutes(-1)
            };

            var saleOnlyOffered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                CategoryId = allowedCategoryId,
                Title = "Desk Lamp",
                Condition = ItemCondition.Good,
                Governorate = "Giza",
                ListingType = ListingType.Sale,
                Status = ListingStatus.Active,
                CreatedAt = DateTime.UtcNow.AddMinutes(-2)
            };

            uow.ListingData.AddRange(new[] { targetListing, eligibleOffered, wrongCategoryOffered, saleOnlyOffered });

            var result = await service.GetProposalContextAsync(targetListing.Id, proposerId);

            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Value);
            Assert.False(result.Value.TargetAcceptAnyCategory);
            Assert.Single(result.Value.TargetAcceptedCategoryIds, allowedCategoryId);
            Assert.Equal("Target Owner", result.Value.TargetOwnerName);
            Assert.Equal("/img/target.jpg", result.Value.TargetListingImagePath);

            Assert.Equal(3, result.Value.MyActiveListings.Count);

            var eligibleDto = result.Value.MyActiveListings.Single(x => x.Listing.Id == eligibleOffered.Id);
            Assert.True(eligibleDto.IsEligible);
            Assert.Null(eligibleDto.IneligibleReason);

            var wrongCatDto = result.Value.MyActiveListings.Single(x => x.Listing.Id == wrongCategoryOffered.Id);
            Assert.False(wrongCatDto.IsEligible);
            Assert.Contains("Category", wrongCatDto.IneligibleReason, StringComparison.OrdinalIgnoreCase);

            var saleOnlyDto = result.Value.MyActiveListings.Single(x => x.Listing.Id == saleOnlyOffered.Id);
            Assert.False(saleOnlyDto.IsEligible);
            Assert.Contains("Sale only", saleOnlyDto.IneligibleReason, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task GetProposalContextAsync_OwnListing_FailsWithValidationError()
        {
            var uow = new FakeUnitOfWork();
            var service = CreateSwapService(uow);
            var ownerId = Guid.NewGuid();

            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active
            };
            uow.ListingData.Add(target);

            var result = await service.GetProposalContextAsync(target.Id, ownerId);

            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.ValidationError, result.ErrorCode);
        }

        [Fact]
        public async Task ProposeSwapAsync_DisallowedCategory_FailsWithValidationError()
        {
            var uow = new FakeUnitOfWork();
            var service = CreateSwapService(uow);

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var allowedCatId = Guid.NewGuid();
            var otherCatId = Guid.NewGuid();

            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                CategoryId = Guid.NewGuid(),
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active,
                AcceptAnyCategory = false,
                ListingAcceptedCategories = new List<ListingAcceptedCategory>
                {
                    new() { CategoryId = allowedCatId }
                }
            };

            var offered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                CategoryId = otherCatId,
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active
            };

            uow.ListingData.AddRange(new[] { target, offered });

            var result = await service.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = target.Id,
                OfferedListingId = offered.Id,
                CashTopUpOffered = 0m
            }, proposerId);

            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.ValidationError, result.ErrorCode);
            Assert.Empty(uow.ProposalData);
        }

        [Fact]
        public async Task ProposeSwapAsync_AllowedCategory_CreatesProposalAndNotifiesOwner()
        {
            var uow = new FakeUnitOfWork();
            var service = CreateSwapService(uow);

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var allowedCatId = Guid.NewGuid();

            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Title = "Camera Lens",
                CategoryId = Guid.NewGuid(),
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active,
                AcceptAnyCategory = false,
                ListingAcceptedCategories = new List<ListingAcceptedCategory>
                {
                    new() { CategoryId = allowedCatId }
                }
            };

            var offered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                Title = "Tripod",
                CategoryId = allowedCatId,
                ListingType = ListingType.Both,
                Status = ListingStatus.Active
            };

            uow.ListingData.AddRange(new[] { target, offered });

            var result = await service.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = target.Id,
                OfferedListingId = offered.Id,
                CashTopUpOffered = 150m,
                Message = "  Interested in trading!  "
            }, proposerId);

            Assert.True(result.IsSuccess);
            var savedProposal = Assert.Single(uow.ProposalData);
            Assert.Equal(result.Value, savedProposal.Id);
            Assert.Equal(ProposalStatus.Pending, savedProposal.Status);
            Assert.Equal(150m, savedProposal.CashTopUpAtProposal);
            Assert.Equal("Interested in trading!", savedProposal.Message);

            var notification = Assert.Single(uow.NotificationData);
            Assert.Equal(ownerId, notification.UserId);
            Assert.Equal(NotificationType.ProposalReceived, notification.Type);
        }

        [Fact]
        public async Task ProposeSwapAsync_DuplicatePendingProposal_FailsWithConflict()
        {
            var uow = new FakeUnitOfWork();
            var service = CreateSwapService(uow);

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();

            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active,
                AcceptAnyCategory = true
            };
            var offered = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active
            };

            uow.ListingData.AddRange(new[] { target, offered });
            uow.ProposalData.Add(new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = target.Id,
                OfferedListingId = offered.Id,
                ProposerId = proposerId,
                Status = ProposalStatus.Pending
            });

            var result = await service.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = target.Id,
                OfferedListingId = offered.Id,
                CashTopUpOffered = 0m
            }, proposerId);

            Assert.False(result.IsSuccess);
            Assert.Equal(ErrorCode.Conflict, result.ErrorCode);
        }

        [Fact]
        public async Task AcceptProposalAsync_ReservesBothListings_ClosesCompetingProposals_AndCreatesOrder()
        {
            var uow = new FakeUnitOfWork();
            var service = CreateSwapService(uow);

            var ownerId = Guid.NewGuid();
            var proposer1Id = Guid.NewGuid();
            var proposer2Id = Guid.NewGuid();

            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Title = "Target Item",
                Governorate = "Cairo",
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active
            };
            var offered1 = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposer1Id,
                Title = "Offered Item 1",
                Governorate = "Alexandria",
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active
            };
            var offered2 = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposer2Id,
                Title = "Offered Item 2",
                Governorate = "Giza",
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active
            };

            var acceptedProposal = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = target.Id,
                TargetListing = target,
                OfferedListingId = offered1.Id,
                OfferedListing = offered1,
                ProposerId = proposer1Id,
                CashTopUpAtProposal = 200m,
                Status = ProposalStatus.Pending
            };

            var competingProposal = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = target.Id,
                TargetListing = target,
                OfferedListingId = offered2.Id,
                OfferedListing = offered2,
                ProposerId = proposer2Id,
                Status = ProposalStatus.Pending
            };

            uow.ProposalData.AddRange(new[] { acceptedProposal, competingProposal });

            // IDOR: non-owner cannot accept
            var unauthorized = await service.AcceptProposalAsync(acceptedProposal.Id, proposer1Id);
            Assert.False(unauthorized.IsSuccess);
            Assert.Equal(ErrorCode.NotFound, unauthorized.ErrorCode);

            var result = await service.AcceptProposalAsync(acceptedProposal.Id, ownerId);

            Assert.True(result.IsSuccess);
            Assert.Equal(ProposalStatus.Accepted, acceptedProposal.Status);
            Assert.Equal(ProposalStatus.Closed, competingProposal.Status);
            Assert.Equal(ListingStatus.Reserved, target.Status);
            Assert.Equal(ListingStatus.Reserved, offered1.Status);
            Assert.Equal(ListingStatus.Active, offered2.Status);

            var order = Assert.Single(uow.OrderData);
            Assert.Equal(result.Value, order.Id);
            Assert.Equal(OrderType.Swap, order.Type);
            Assert.Equal(OrderStatus.AwaitingConfirmation, order.Status);
            Assert.Equal(2, order.OrderItems.Count);
            Assert.Equal(2, order.OrderParties.Count);

            Assert.Contains(uow.NotificationData, n => n.UserId == proposer1Id && n.Type == NotificationType.ProposalAccepted);
            Assert.Contains(uow.NotificationData, n => n.UserId == proposer2Id && n.Type == NotificationType.ProposalClosed);
        }

        [Fact]
        public async Task RejectAndCancelProposalAsync_EnforceAuthorizationAndNotifyCounterparty()
        {
            var uow = new FakeUnitOfWork();
            var service = CreateSwapService(uow);

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var attackerId = Guid.NewGuid();

            var target = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                Title = "Target Bike",
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active
            };

            var proposal1 = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = target.Id,
                TargetListing = target,
                ProposerId = proposerId,
                Status = ProposalStatus.Pending
            };

            var proposal2 = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = target.Id,
                TargetListing = target,
                ProposerId = proposerId,
                Status = ProposalStatus.Pending
            };

            uow.ProposalData.AddRange(new[] { proposal1, proposal2 });

            // IDOR: non-owner cannot reject
            var badReject = await service.RejectProposalAsync(proposal1.Id, attackerId, "nope");
            Assert.False(badReject.IsSuccess);
            Assert.Equal(ErrorCode.NotFound, badReject.ErrorCode);

            var rejectRes = await service.RejectProposalAsync(proposal1.Id, ownerId, " Not interested ");
            Assert.True(rejectRes.IsSuccess);
            Assert.Equal(ProposalStatus.Rejected, proposal1.Status);
            Assert.Equal("Not interested", proposal1.ResponseReason);
            Assert.Contains(uow.NotificationData, n => n.UserId == proposerId && n.Type == NotificationType.ProposalRejected);

            // IDOR: non-proposer cannot cancel
            var badCancel = await service.CancelProposalAsync(proposal2.Id, ownerId);
            Assert.False(badCancel.IsSuccess);
            Assert.Equal(ErrorCode.NotFound, badCancel.ErrorCode);

            var cancelRes = await service.CancelProposalAsync(proposal2.Id, proposerId);
            Assert.True(cancelRes.IsSuccess);
            Assert.Equal(ProposalStatus.Cancelled, proposal2.Status);
            Assert.Contains(uow.NotificationData, n => n.UserId == ownerId && n.Type == NotificationType.ProposalCancelled);
        }

        private static SwapService CreateSwapService(FakeUnitOfWork uow)
        {
            var timeProvider = new FakeTimeProvider();
            var feeCalculator = new FeeCalculator();
            var notificationService = new NotificationService(uow, timeProvider);
            return new SwapService(uow, feeCalculator, notificationService, timeProvider);
        }

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            public List<Listing> ListingData { get; } = new();
            public List<SwapProposal> ProposalData { get; } = new();
            public List<Order> OrderData { get; } = new();
            public List<Notification> NotificationData { get; } = new();
            public FeeSettings FeeSettingsData { get; set; } = new()
            {
                Id = 1,
                SaleCommissionPercent = 5m,
                ShippingFee = 50m,
                SwapFeePerParty = 30m
            };

            public IListingRepository Listings { get; }
            public IOrderRepository Orders { get; }
            public ISwapProposalRepository SwapProposals { get; }
            public INotificationRepository Notifications { get; }
            public IReviewRepository Reviews { get; }
            public ISettingsRepository Settings { get; }

            public IGenericRepository<OrderNote> OrderNotes => throw new NotImplementedException();
            public ISwapOrderRepository SwapOrders => throw new NotImplementedException();
            public IAddressRepository Addresses => throw new NotImplementedException();
            public IFavoriteRepository Favorites => throw new NotImplementedException();
            public IAuditLogRepository AuditLogs => throw new NotImplementedException();
            public ICategoryRepository Categories => throw new NotImplementedException();
            public IGenericRepository<Report> Reports => throw new NotImplementedException();
            public IWalletRepository Wallets => throw new NotImplementedException();

            public bool HasActiveTransaction { get; private set; }

            public FakeUnitOfWork()
            {
                Listings = CreateProxy<IListingRepository>(new FakeListingRepo(ListingData));
                Orders = CreateProxy<IOrderRepository>(new FakeOrderRepo(OrderData));
                SwapProposals = CreateProxy<ISwapProposalRepository>(new FakeSwapProposalRepo(ProposalData));
                Notifications = CreateProxy<INotificationRepository>(new FakeNotificationRepo(NotificationData));
                Reviews = CreateProxy<IReviewRepository>(new FakeReviewRepo());
                Settings = CreateProxy<ISettingsRepository>(new FakeSettingsRepo(FeeSettingsData));
            }

            public IGenericRepository<T> Repository<T>() where T : class => throw new NotImplementedException();
            public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
            public int SaveChanges() => 1;
            public Task BeginTransactionAsync(CancellationToken cancellationToken = default) { HasActiveTransaction = true; return Task.CompletedTask; }
            public Task CommitAsync(CancellationToken cancellationToken = default) { HasActiveTransaction = false; return Task.CompletedTask; }
            public Task RollbackAsync(CancellationToken cancellationToken = default) { HasActiveTransaction = false; return Task.CompletedTask; }
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
            public void Dispose() { }

            private static TInterface CreateProxy<TInterface>(object target) where TInterface : class
            {
                var proxy = DispatchProxy.Create<TInterface, FallbackProxy>();
                ((FallbackProxy)(object)proxy).Target = target;
                return proxy;
            }

            private class FallbackProxy : DispatchProxy
            {
                public object Target { get; set; } = null!;

                protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
                {
                    if (targetMethod == null) return null;
                    var impl = Target.GetType().GetMethod(targetMethod.Name, targetMethod.GetParameters().Select(p => p.ParameterType).ToArray());
                    if (impl != null)
                    {
                        return impl.Invoke(Target, args);
                    }
                    throw new NotImplementedException($"{Target.GetType().Name}.{targetMethod.Name}");
                }
            }

            private sealed class FakeListingRepo
            {
                private readonly List<Listing> _data;
                public FakeListingRepo(List<Listing> data) => _data = data;
                public IQueryable<Listing> Query(bool track = false) => _data.AsTestAsyncQueryable();
            }

            private sealed class FakeSwapProposalRepo
            {
                private readonly List<SwapProposal> _data;
                public FakeSwapProposalRepo(List<SwapProposal> data) => _data = data;
                public IQueryable<SwapProposal> Query(bool track = false) => _data.AsTestAsyncQueryable();
                public Task AddAsync(SwapProposal entity, CancellationToken ct = default)
                {
                    _data.Add(entity);
                    return Task.CompletedTask;
                }
                public Task<bool> HasPendingProposalAsync(Guid targetListingId, Guid offeredListingId, CancellationToken ct = default) =>
                    Task.FromResult(_data.Any(p => p.TargetListingId == targetListingId && p.OfferedListingId == offeredListingId && p.Status == ProposalStatus.Pending));
            }

            private sealed class FakeOrderRepo
            {
                private readonly List<Order> _data;
                public FakeOrderRepo(List<Order> data) => _data = data;
                public Task AddAsync(Order entity, CancellationToken ct = default)
                {
                    _data.Add(entity);
                    return Task.CompletedTask;
                }
                public Task<bool> HasActiveOrderForListingAsync(Guid listingId, CancellationToken ct = default) =>
                    Task.FromResult(_data.Any(o =>
                        o.OrderItems.Any(i => i.ListingId == listingId && i.IsActive) &&
                        o.Status != OrderStatus.Cancelled &&
                        o.Status != OrderStatus.Completed));
            }

            private sealed class FakeNotificationRepo
            {
                private readonly List<Notification> _data;
                public FakeNotificationRepo(List<Notification> data) => _data = data;
                public void Add(Notification entity) => _data.Add(entity);
            }

            private sealed class FakeReviewRepo
            {
                public Task<(decimal AverageRating, int Count)> GetUserRatingStatsAsync(Guid reviewedUserId, CancellationToken ct = default) =>
                    Task.FromResult((0m, 0));
            }

            private sealed class FakeSettingsRepo
            {
                private readonly FeeSettings _settings;
                public FakeSettingsRepo(FeeSettings settings) => _settings = settings;
                public Task<FeeSettings> GetFeeSettingsAsync(CancellationToken ct = default) => Task.FromResult(_settings);
            }
        }
    }
}
