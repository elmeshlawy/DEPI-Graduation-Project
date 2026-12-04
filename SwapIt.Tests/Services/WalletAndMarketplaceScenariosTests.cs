using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.DTOs.Listing;
using SwapIt.BLL.DTOs.Order;
using SwapIt.BLL.DTOs.Swap;
using SwapIt.BLL.DTOs.Wallet;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Implementations;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Implementations;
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
    public class WalletAndMarketplaceScenariosTests
    {
        private static AppDbContext CreateQueryOnlyDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=SwapIt_QueryTranslationTest;Trusted_Connection=True;")
                .Options;
            return new AppDbContext(options);
        }

        [Fact]
        public void EfCoreQuery_ExploreExclusion_AndWalletQueries_TranslateCleanlyToSql()
        {
            using var db = CreateQueryOnlyDbContext();
            var aliceId = Guid.NewGuid();
            var walletId = Guid.NewGuid();

            var exploreSql = db.Listings.AsNoTracking()
                .Where(l => l.Status == ListingStatus.Active && l.OwnerId != aliceId)
                .OrderByDescending(l => l.CreatedAt)
                .Skip(0)
                .Take(12)
                .Include(l => l.ListingImages.OrderBy(i => i.SortOrder))
                .Include(l => l.Category)
                .ToQueryString();

            Assert.Contains("OwnerId", exploreSql, StringComparison.Ordinal);

            var walletSql = db.Wallets.AsNoTracking()
                .Where(w => w.UserId == aliceId)
                .ToQueryString();
            Assert.Contains("Wallets", walletSql, StringComparison.Ordinal);

            var txSql = db.WalletTransactions.AsNoTracking()
                .Where(t => t.WalletId == walletId)
                .Include(t => t.Order)
                .OrderByDescending(t => t.CreatedAt)
                .Take(100)
                .ToQueryString();
            Assert.Contains("WalletTransactions", txSql, StringComparison.Ordinal);
        }

        [Fact]
        public async Task Scenario1_ExploreExcludesOwnListings_BeforeCountingAndPagination_WhileSwapPickerShowsEligibleOwnItems_AndRejectsNonOwnedOffer()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));
            var notificationService = new NotificationService(uow, time);
            var listingService = new ListingService(uow, new FakeFileStorageService(), notificationService, time);
            var swapService = new SwapService(uow, new FeeCalculator(), notificationService, time);

            var aliceId = Guid.NewGuid();
            var bobId = Guid.NewGuid();
            var charlieId = Guid.NewGuid();
            var catElectronics = Guid.NewGuid();
            var catBooks = Guid.NewGuid();

            var aliceCamera = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = aliceId,
                CategoryId = catElectronics,
                Title = "Alice Mirrorless Camera",
                Condition = ItemCondition.LikeNew,
                Governorate = "Cairo",
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active,
                CreatedAt = DateTime.UtcNow.AddMinutes(-1)
            };
            var bobLaptop = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = bobId,
                CategoryId = catElectronics,
                Title = "Bob Laptop",
                Condition = ItemCondition.Good,
                Governorate = "Giza",
                ListingType = ListingType.Both,
                Price = 15000m,
                AcceptAnyCategory = false,
                ListingAcceptedCategories = new List<ListingAcceptedCategory>
                {
                    new() { CategoryId = catElectronics }
                },
                Status = ListingStatus.Active,
                CreatedAt = DateTime.UtcNow.AddMinutes(-2)
            };
            var charlieBook = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = charlieId,
                CategoryId = catBooks,
                Title = "Charlie Novel",
                Condition = ItemCondition.Good,
                Governorate = "Cairo",
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active,
                CreatedAt = DateTime.UtcNow.AddMinutes(-3)
            };

            store.Listings.AddRange(new[] { aliceCamera, bobLaptop, charlieBook });

            // 1. Alice browses Explore: cannot see her own camera; totalCount reflects exclusion before pagination
            var aliceExplore = await listingService.BrowseAsync(new ListingFilterDto
            {
                ExcludeOwnerId = aliceId,
                Page = 1,
                PageSize = 1
            }, page: 1);

            Assert.True(aliceExplore.IsSuccess);
            Assert.Equal(2, aliceExplore.Value.TotalCount);
            Assert.Equal(2, aliceExplore.Value.TotalPages);
            Assert.Single(aliceExplore.Value.Items);
            Assert.Equal(bobLaptop.Id, aliceExplore.Value.Items[0].Id);

            // Page 2 for Alice has Charlie's book, never Alice's camera
            var alicePage2 = await listingService.BrowseAsync(new ListingFilterDto
            {
                ExcludeOwnerId = aliceId,
                Page = 2,
                PageSize = 1
            }, page: 2);
            Assert.Single(alicePage2.Value.Items);
            Assert.Equal(charlieBook.Id, alicePage2.Value.Items[0].Id);

            // 2. Bob browses Explore: CAN see Alice's camera
            var bobExplore = await listingService.BrowseAsync(new ListingFilterDto
            {
                ExcludeOwnerId = bobId,
                ListingType = ListingType.Swap
            });
            Assert.Contains(bobExplore.Value.Items, i => i.Id == aliceCamera.Id);
            Assert.DoesNotContain(bobExplore.Value.Items, i => i.Id == bobLaptop.Id);

            // 3. Guest browses Explore: sees all 3 active listings
            var guestExplore = await listingService.BrowseAsync(new ListingFilterDto());
            Assert.Equal(3, guestExplore.Value.TotalCount);

            // 4. Alice's My Listings still includes her camera
            var aliceMyListings = await listingService.GetMyListingsAsync(aliceId);
            Assert.Contains(aliceMyListings.Value.Listings, l => l.Id == aliceCamera.Id);

            // 5. Alice opens Propose Swap on Bob's compatible listing: she can select her camera
            var pickerContext = await swapService.GetProposalContextAsync(bobLaptop.Id, aliceId);
            Assert.True(pickerContext.IsSuccess);
            var cameraOption = Assert.Single(pickerContext.Value.MyActiveListings);
            Assert.Equal(aliceCamera.Id, cameraOption.Listing.Id);
            Assert.True(cameraOption.IsEligible);

            // 6. Tampered submission using Charlie's listing ID is rejected
            var tamperedSubmit = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = bobLaptop.Id,
                OfferedListingId = charlieBook.Id
            }, aliceId);

            Assert.False(tamperedSubmit.IsSuccess);
            Assert.Equal(ErrorCode.ValidationError, tamperedSubmit.ErrorCode);
            Assert.Empty(store.SwapProposals);
        }

        [Fact]
        public async Task Scenario2_SwapProposalLeavesItemsActive_AcceptReservesBothCreatesOneOrderClosesCompeting_AndRejectsRepeatOrUnavailable()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 11, 0, 0, TimeSpan.Zero));
            var notificationService = new NotificationService(uow, time);
            var swapService = new SwapService(uow, new FeeCalculator(), notificationService, time);

            var aliceId = Guid.NewGuid();
            var bobId = Guid.NewGuid();
            var daveId = Guid.NewGuid();
            var catId = Guid.NewGuid();

            var aliceCamera = new Listing { Id = Guid.NewGuid(), OwnerId = aliceId, CategoryId = catId, Title = "Alice Camera", Governorate = "Cairo", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            var bobBike = new Listing { Id = Guid.NewGuid(), OwnerId = bobId, CategoryId = catId, Title = "Bob Bicycle", Governorate = "Giza", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            var daveWatch = new Listing { Id = Guid.NewGuid(), OwnerId = daveId, CategoryId = catId, Title = "Dave Watch", Governorate = "Cairo", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            store.Listings.AddRange(new[] { aliceCamera, bobBike, daveWatch });

            var propBobRes = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = aliceCamera.Id,
                OfferedListingId = bobBike.Id
            }, bobId);
            var propDaveRes = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = aliceCamera.Id,
                OfferedListingId = daveWatch.Id
            }, daveId);

            Assert.True(propBobRes.IsSuccess);
            Assert.True(propDaveRes.IsSuccess);
            // Both items remain active after proposing
            Assert.Equal(ListingStatus.Active, aliceCamera.Status);
            Assert.Equal(ListingStatus.Active, bobBike.Status);

            // Accepting Bob's proposal reserves both, creates 1 swap order, closes Dave's competing proposal
            var acceptRes = await swapService.AcceptProposalAsync(propBobRes.Value, aliceId);
            Assert.True(acceptRes.IsSuccess);
            Assert.Equal(ListingStatus.Reserved, aliceCamera.Status);
            Assert.Equal(ListingStatus.Reserved, bobBike.Status);
            Assert.Equal(ListingStatus.Active, daveWatch.Status);
            Assert.Single(store.Orders);
            Assert.Equal(ProposalStatus.Closed, store.SwapProposals.Single(p => p.Id == propDaveRes.Value).Status);

            // Stale / repeated acceptance cannot create a second order
            var repeatAccept = await swapService.AcceptProposalAsync(propBobRes.Value, aliceId);
            Assert.False(repeatAccept.IsSuccess);
            Assert.Single(store.Orders);

            var staleCompetingAccept = await swapService.AcceptProposalAsync(propDaveRes.Value, aliceId);
            Assert.False(staleCompetingAccept.IsSuccess);
            Assert.Single(store.Orders);

            // Proposal where one item became unavailable before acceptance leaves no partial changes
            var aliceExtra = new Listing { Id = Guid.NewGuid(), OwnerId = aliceId, CategoryId = catId, Title = "Alice Extra", Governorate = "Cairo", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            var bobExtra = new Listing { Id = Guid.NewGuid(), OwnerId = bobId, CategoryId = catId, Title = "Bob Extra", Governorate = "Giza", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            store.Listings.AddRange(new[] { aliceExtra, bobExtra });
            var pendingProp = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = aliceExtra.Id,
                OfferedListingId = bobExtra.Id
            }, bobId);
            Assert.True(pendingProp.IsSuccess);

            bobExtra.Status = ListingStatus.Reserved; // became unavailable
            var unavailableAccept = await swapService.AcceptProposalAsync(pendingProp.Value, aliceId);
            Assert.False(unavailableAccept.IsSuccess);
            Assert.Equal(ListingStatus.Active, aliceExtra.Status); // no partial reservation
            Assert.Equal(ProposalStatus.Pending, store.SwapProposals.Single(p => p.Id == pendingProp.Value).Status);
            Assert.Single(store.Orders);
        }

        [Fact]
        public async Task Scenario3_And_4_ShortfallTopUpCheckout_SellerCreditedOnlyAtCompleted_WithdrawalAndRetries()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));

            store.FeeSettings = new FeeSettings
            {
                Id = 1,
                SaleCommissionPercent = 10m,
                ShippingFee = 60m,
                SwapFeePerParty = 30m
            };

            var buyerId = Guid.NewGuid();
            var sellerId = Guid.NewGuid();
            var adminId = Guid.NewGuid();

            store.Users.Add(new ApplicationUser { Id = buyerId, FullName = "Alice Buyer", Email = "alice@test.local" });
            store.Users.Add(new ApplicationUser { Id = sellerId, FullName = "Bob Seller", Email = "bob@test.local" });
            store.Users.Add(new ApplicationUser { Id = adminId, FullName = "Admin", Email = "admin@test.local" });

            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = buyerId, Balance = 1000m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = sellerId, Balance = 0m });

            var buyerAddress = new Address
            {
                Id = Guid.NewGuid(),
                UserId = buyerId,
                Label = "Home",
                Street = "10 Nile St",
                City = "Cairo",
                Governorate = "Cairo",
                PhoneNumber = "01012345678",
                IsDefault = true
            };
            store.Addresses.Add(buyerAddress);

            var listing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = sellerId,
                Title = "Camera Kit",
                ListingType = ListingType.Sale,
                Price = 1000m,
                Status = ListingStatus.Active,
                Governorate = "Cairo"
            };
            store.Listings.Add(listing);

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var saleOrderService = new SaleOrderService(uow, new FeeCalculator(), lifecycleService, notificationService, walletService, time);

            // Scenario 3: Buyer with 1,000 sees shortfall of 60
            var summaryRes = await saleOrderService.GetCheckoutSummaryAsync(listing.Id, buyerId);
            Assert.True(summaryRes.IsSuccess);
            Assert.Equal(1000m, summaryRes.Value.ItemPrice);
            Assert.Equal(60m, summaryRes.Value.ShippingFee);
            Assert.Equal(1060m, summaryRes.Value.TotalAmount);
            Assert.Equal(1000m, summaryRes.Value.WalletBalance);
            Assert.Equal(60m, summaryRes.Value.Shortfall);
            Assert.False(summaryRes.Value.HasSufficientFunds);

            // Topping up 60 leaves 1,060 and creates no order
            var topUpRes = await walletService.TopUpFromCardAsync(buyerId, new WalletCardOperationDto
            {
                TestCardId = TestCardCatalog.DefaultApprovedCardId,
                Amount = 60m,
                IdempotencyKey = "topup-60"
            });
            Assert.True(topUpRes.IsSuccess);
            Assert.Equal(1060m, topUpRes.Value.NewBalance);
            Assert.Empty(store.Orders);

            // Confirming checkout creates 1 order, reserves item, leaves buyer with 0
            var placeRes = await saleOrderService.PlaceOrderAsync(new PlaceSaleOrderDto
            {
                ListingId = listing.Id,
                DeliveryAddressId = buyerAddress.Id,
                PaymentMethod = PaymentMethod.Wallet
            }, buyerId);

            Assert.True(placeRes.IsSuccess);
            var order = Assert.Single(store.Orders);
            Assert.Equal(PaymentMethod.Wallet, order.PaymentMethod);
            Assert.Equal(PaymentStatus.Paid, order.PaymentStatus);
            Assert.Equal(1060m, order.TotalAmount);
            Assert.Equal(100m, order.CommissionAmount);
            Assert.Equal(ListingStatus.Reserved, listing.Status);
            Assert.Equal(0m, store.Wallets.Single(w => w.UserId == buyerId).Balance);

            // Scenario 4: Seller still has 0 at Confirmed, Shipped, Delivered
            Assert.True((await saleOrderService.SellerConfirmOrderAsync(order.Id, sellerId)).IsSuccess);
            Assert.Equal(0m, store.Wallets.Single(w => w.UserId == sellerId).Balance);

            Assert.True((await lifecycleService.TransitionStatusAsync(order.Id, OrderStatus.Shipped, adminId, "Admin", courierName: "Bosta", trackingNumber: "TRK-100")).IsSuccess);
            Assert.Equal(0m, store.Wallets.Single(w => w.UserId == sellerId).Balance);

            Assert.True((await lifecycleService.TransitionStatusAsync(order.Id, OrderStatus.Delivered, adminId, "Admin")).IsSuccess);
            Assert.Equal(0m, store.Wallets.Single(w => w.UserId == sellerId).Balance);

            // At Completed, seller receives 900 (1,000 - 10% commission, shipping excluded)
            Assert.True((await saleOrderService.BuyerConfirmReceiptAsync(order.Id, buyerId)).IsSuccess);
            Assert.Equal(OrderStatus.Completed, order.Status);
            Assert.Equal(ListingStatus.Sold, listing.Status);
            Assert.Equal(900m, store.Wallets.Single(w => w.UserId == sellerId).Balance);

            // Repeating completion cannot credit seller twice
            var repeatComplete = await saleOrderService.BuyerConfirmReceiptAsync(order.Id, buyerId);
            Assert.False(repeatComplete.IsSuccess);
            Assert.Equal(900m, store.Wallets.Single(w => w.UserId == sellerId).Balance);

            // Withdrawing 400 leaves 500
            var withdrawKey = "wdr-400";
            var w1 = await walletService.WithdrawToCardAsync(sellerId, new WalletCardOperationDto
            {
                TestCardId = TestCardCatalog.DefaultApprovedCardId,
                Amount = 400m,
                IdempotencyKey = withdrawKey
            });
            Assert.True(w1.IsSuccess);
            Assert.Equal(500m, w1.Value.NewBalance);

            // Retrying same withdrawal leaves 500
            var wRetry = await walletService.WithdrawToCardAsync(sellerId, new WalletCardOperationDto
            {
                TestCardId = TestCardCatalog.DefaultApprovedCardId,
                Amount = 400m,
                IdempotencyKey = withdrawKey
            });
            Assert.True(wRetry.IsSuccess);
            Assert.Equal(500m, wRetry.Value.NewBalance);
            Assert.Equal(500m, store.Wallets.Single(w => w.UserId == sellerId).Balance);

            // New withdrawal of 600 is rejected
            var wTooMuch = await walletService.WithdrawToCardAsync(sellerId, new WalletCardOperationDto
            {
                TestCardId = TestCardCatalog.DefaultApprovedCardId,
                Amount = 600m,
                IdempotencyKey = "wdr-600"
            });
            Assert.False(wTooMuch.IsSuccess);
            Assert.Equal(500m, store.Wallets.Single(w => w.UserId == sellerId).Balance);

            // Two legitimate transactions for the same amount (with distinct keys) both succeed
            var wLegit1 = await walletService.WithdrawToCardAsync(sellerId, new WalletCardOperationDto
            {
                TestCardId = TestCardCatalog.DefaultApprovedCardId,
                Amount = 200m,
                IdempotencyKey = "wdr-legit-1"
            });
            var wLegit2 = await walletService.WithdrawToCardAsync(sellerId, new WalletCardOperationDto
            {
                TestCardId = TestCardCatalog.DefaultApprovedCardId,
                Amount = 200m,
                IdempotencyKey = "wdr-legit-2"
            });
            Assert.True(wLegit1.IsSuccess);
            Assert.True(wLegit2.IsSuccess);
            Assert.Equal(100m, store.Wallets.Single(w => w.UserId == sellerId).Balance);
        }

        [Fact]
        public async Task Scenario5_CancellationAndRejection_RefundFullAmountToBuyer_CreditNothingToSeller_ReleaseItem_AndPreventDuplicateRefund()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 13, 0, 0, TimeSpan.Zero));
            store.FeeSettings = new FeeSettings { Id = 1, SaleCommissionPercent = 10m, ShippingFee = 60m, SwapFeePerParty = 30m };

            var buyerId = Guid.NewGuid();
            var sellerId = Guid.NewGuid();
            store.Users.Add(new ApplicationUser { Id = buyerId, FullName = "Buyer" });
            store.Users.Add(new ApplicationUser { Id = sellerId, FullName = "Seller" });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = buyerId, Balance = 1060m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = sellerId, Balance = 0m });

            var addr = new Address { Id = Guid.NewGuid(), UserId = buyerId, Label = "Home", Street = "1 St", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01011111111" };
            store.Addresses.Add(addr);

            var listing = new Listing { Id = Guid.NewGuid(), OwnerId = sellerId, Title = "Lens", ListingType = ListingType.Sale, Price = 1000m, Status = ListingStatus.Active, Governorate = "Cairo" };
            store.Listings.Add(listing);

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var saleOrderService = new SaleOrderService(uow, new FeeCalculator(), lifecycleService, notificationService, walletService, time);

            var placeRes = await saleOrderService.PlaceOrderAsync(new PlaceSaleOrderDto
            {
                ListingId = listing.Id,
                DeliveryAddressId = addr.Id,
                PaymentMethod = PaymentMethod.Wallet
            }, buyerId);
            Assert.True(placeRes.IsSuccess);
            var orderId = placeRes.Value.OrderId;
            Assert.Equal(0m, store.Wallets.Single(w => w.UserId == buyerId).Balance);

            // Seller rejects order -> buyer gets full 1,060 back, seller gets 0, listing is Active
            var rejectRes = await saleOrderService.SellerRejectOrderAsync(orderId, sellerId, "Out of stock");
            Assert.True(rejectRes.IsSuccess);
            Assert.Equal(1060m, store.Wallets.Single(w => w.UserId == buyerId).Balance);
            Assert.Equal(0m, store.Wallets.Single(w => w.UserId == sellerId).Balance);
            Assert.Equal(ListingStatus.Active, listing.Status);
            Assert.Equal(PaymentStatus.Refunded, store.Orders.Single(o => o.Id == orderId).PaymentStatus);

            // Repeating cancellation does not issue a second refund
            var repeatCancel = await saleOrderService.BuyerCancelOrderAsync(orderId, buyerId, "Cancel again");
            Assert.False(repeatCancel.IsSuccess);
            Assert.Equal(1060m, store.Wallets.Single(w => w.UserId == buyerId).Balance);
            Assert.Single(store.WalletTransactions, t => t.OrderId == orderId && t.Type == WalletTransactionType.Refund);

            // Admin cancellation route uses the same shared transition path and refunds buyer in full
            var adminId = Guid.NewGuid();
            var identityBridge = new FakeIdentityBridge();
            identityBridge.SetAdmin(adminId, true);
            var adminOrderService = new AdminOrderService(uow, lifecycleService, new OrderStateMachine(), auditService, identityBridge, time);

            var placeRes2 = await saleOrderService.PlaceOrderAsync(new PlaceSaleOrderDto
            {
                ListingId = listing.Id,
                DeliveryAddressId = addr.Id,
                PaymentMethod = PaymentMethod.Wallet
            }, buyerId);
            Assert.True(placeRes2.IsSuccess);
            Assert.Equal(0m, store.Wallets.Single(w => w.UserId == buyerId).Balance);

            var adminCancelRes = await adminOrderService.CancelOrderAsync(adminId, placeRes2.Value.OrderId, "Admin dispute cancellation");
            Assert.True(adminCancelRes.IsSuccess);
            Assert.Equal(1060m, store.Wallets.Single(w => w.UserId == buyerId).Balance);
            Assert.Equal(ListingStatus.Active, listing.Status);
            Assert.Equal(PaymentStatus.Refunded, store.Orders.Single(o => o.Id == placeRes2.Value.OrderId).PaymentStatus);
        }

        [Fact]
        public async Task Scenario6_DeclinedCards_ConcurrencyGuards_HistoricalCodPreserved_AndCodRejectedForNewSales()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 14, 0, 0, TimeSpan.Zero));
            store.FeeSettings = new FeeSettings { Id = 1, SaleCommissionPercent = 10m, ShippingFee = 60m, SwapFeePerParty = 30m };

            var buyerId = Guid.NewGuid();
            var sellerId = Guid.NewGuid();
            var buyer2Id = Guid.NewGuid();
            store.Users.Add(new ApplicationUser { Id = buyerId, FullName = "Buyer 1" });
            store.Users.Add(new ApplicationUser { Id = buyer2Id, FullName = "Buyer 2" });
            store.Users.Add(new ApplicationUser { Id = sellerId, FullName = "Seller" });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = buyerId, Balance = 500m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = buyer2Id, Balance = 2000m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = sellerId, Balance = 0m });

            var addr1 = new Address { Id = Guid.NewGuid(), UserId = buyerId, Label = "H1", Street = "S1", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01000000001" };
            var addr2 = new Address { Id = Guid.NewGuid(), UserId = buyer2Id, Label = "H2", Street = "S2", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01000000002" };
            store.Addresses.AddRange(new[] { addr1, addr2 });

            var listing = new Listing { Id = Guid.NewGuid(), OwnerId = sellerId, Title = "Tripod", ListingType = ListingType.Sale, Price = 1000m, Status = ListingStatus.Active, Governorate = "Cairo" };
            store.Listings.Add(listing);

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var saleOrderService = new SaleOrderService(uow, new FeeCalculator(), lifecycleService, notificationService, walletService, time);

            // 1. Declined top-up leaves balance unchanged
            var declinedTopUp = await walletService.TopUpFromCardAsync(buyerId, new WalletCardOperationDto
            {
                TestCardId = TestCardCatalog.DeclinedCardId,
                Amount = 500m
            });
            Assert.False(declinedTopUp.IsSuccess);
            Assert.Equal(500m, store.Wallets.Single(w => w.UserId == buyerId).Balance);

            // 2. Failed payout leaves balance unchanged
            var failedPayout = await walletService.WithdrawToCardAsync(buyerId, new WalletCardOperationDto
            {
                TestCardId = TestCardCatalog.FailedPayoutCardId,
                Amount = 100m
            });
            Assert.False(failedPayout.IsSuccess);
            Assert.Equal(500m, store.Wallets.Single(w => w.UserId == buyerId).Balance);

            // 3. New sale cannot select CashOnDelivery or OnlineSimulated even via manual DTO submission
            foreach (var disallowedMethod in new[] { PaymentMethod.CashOnDelivery, PaymentMethod.OnlineSimulated })
            {
                var disallowedAttempt = await saleOrderService.PlaceOrderAsync(new PlaceSaleOrderDto
                {
                    ListingId = listing.Id,
                    DeliveryAddressId = addr1.Id,
                    PaymentMethod = disallowedMethod
                }, buyerId);
                Assert.False(disallowedAttempt.IsSuccess);
                Assert.Equal(ErrorCode.ValidationError, disallowedAttempt.ErrorCode);
                Assert.Equal(ListingStatus.Active, listing.Status);
                Assert.Equal(500m, store.Wallets.Single(w => w.UserId == buyerId).Balance);
            }

            // 4. Concurrency conflict during checkout rolls back and leaves unsuccessful buyer's wallet untouched
            uow.ThrowConcurrencyOnNextSave = true;
            var conflictCheckout = await saleOrderService.PlaceOrderAsync(new PlaceSaleOrderDto
            {
                ListingId = listing.Id,
                DeliveryAddressId = addr2.Id,
                PaymentMethod = PaymentMethod.Wallet
            }, buyer2Id);
            Assert.False(conflictCheckout.IsSuccess);
            Assert.Equal(ErrorCode.Conflict, conflictCheckout.ErrorCode);
            Assert.Equal(2000m, store.Wallets.Single(w => w.UserId == buyer2Id).Balance);
            Assert.Empty(store.Orders);

            // 5. Historical COD order remains readable, and completing or cancelling it never creates wallet payouts/refunds
            var codOrderId = Guid.NewGuid();
            var codOrder = new Order
            {
                Id = codOrderId,
                OrderNumber = "ORD-20261119-COD1",
                Type = OrderType.Sale,
                Status = OrderStatus.Delivered,
                PaymentMethod = PaymentMethod.CashOnDelivery,
                PaymentStatus = PaymentStatus.Unpaid,
                ItemPrice = 500m,
                CommissionPercent = 10m,
                CommissionAmount = 50m,
                ShippingFee = 60m,
                TotalAmount = 560m,
                OrderParties = new List<OrderParty>
                {
                    new() { Id = Guid.NewGuid(), OrderId = codOrderId, UserId = buyerId, Role = PartyRole.Buyer, User = store.Users.First(u => u.Id == buyerId) },
                    new() { Id = Guid.NewGuid(), OrderId = codOrderId, UserId = sellerId, Role = PartyRole.Seller, User = store.Users.First(u => u.Id == sellerId) }
                },
                OrderItems = new List<OrderItem>
                {
                    new() { Id = Guid.NewGuid(), OrderId = codOrderId, ListingId = listing.Id, TitleSnapshot = "Historical COD", PriceSnapshot = 500m, IsActive = true }
                }
            };
            store.Orders.Add(codOrder);

            var readCod = await saleOrderService.GetBuyerOrderDetailsAsync(codOrderId, buyerId);
            Assert.True(readCod.IsSuccess);
            Assert.Equal(PaymentMethod.CashOnDelivery, readCod.Value.PaymentMethod);

            // Completing historical COD order marks Paid but does NOT credit seller wallet
            var completeCod = await saleOrderService.BuyerConfirmReceiptAsync(codOrderId, buyerId);
            Assert.True(completeCod.IsSuccess);
            Assert.Equal(0m, store.Wallets.Single(w => w.UserId == sellerId).Balance);
            Assert.DoesNotContain(store.WalletTransactions, t => t.OrderId == codOrderId);

            // Cancelling a historical Pending COD order does NOT refund buyer wallet
            var codCancelOrderId = Guid.NewGuid();
            var codPending = new Order
            {
                Id = codCancelOrderId,
                OrderNumber = "ORD-20261119-COD2",
                Type = OrderType.Sale,
                Status = OrderStatus.Pending,
                PaymentMethod = PaymentMethod.CashOnDelivery,
                PaymentStatus = PaymentStatus.Unpaid,
                ItemPrice = 500m,
                ShippingFee = 60m,
                TotalAmount = 560m,
                OrderParties = new List<OrderParty>
                {
                    new() { Id = Guid.NewGuid(), OrderId = codCancelOrderId, UserId = buyerId, Role = PartyRole.Buyer },
                    new() { Id = Guid.NewGuid(), OrderId = codCancelOrderId, UserId = sellerId, Role = PartyRole.Seller }
                }
            };
            store.Orders.Add(codPending);

            var cancelCod = await saleOrderService.BuyerCancelOrderAsync(codCancelOrderId, buyerId, "Changed mind");
            Assert.True(cancelCod.IsSuccess);
            Assert.Equal(500m, store.Wallets.Single(w => w.UserId == buyerId).Balance);
            Assert.DoesNotContain(store.WalletTransactions, t => t.OrderId == codCancelOrderId);
        }

        [Fact]
        public async Task SwapWalletFlow_BothParticipantsPayFromWallet_PriceDifferenceCreditedAtCompleted_AndRejectsNonWalletMethods()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 15, 0, 0, TimeSpan.Zero));
            store.FeeSettings = new FeeSettings { Id = 1, SaleCommissionPercent = 10m, ShippingFee = 60m, SwapFeePerParty = 30m };

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var adminId = Guid.NewGuid();
            var catId = Guid.NewGuid();

            store.Users.Add(new ApplicationUser { Id = ownerId, FullName = "Owner" });
            store.Users.Add(new ApplicationUser { Id = proposerId, FullName = "Proposer" });
            store.Users.Add(new ApplicationUser { Id = adminId, FullName = "Admin" });

            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 100m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 50m });

            var ownerAddr = new Address { Id = Guid.NewGuid(), UserId = ownerId, Label = "Home", Street = "1 Owner St", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01011111111" };
            var proposerAddr = new Address { Id = Guid.NewGuid(), UserId = proposerId, Label = "Home", Street = "2 Proposer St", City = "Giza", Governorate = "Giza", PhoneNumber = "01022222222" };
            store.Addresses.AddRange(new[] { ownerAddr, proposerAddr });

            var ownerListing = new Listing { Id = Guid.NewGuid(), OwnerId = ownerId, CategoryId = catId, Title = "Laptop", Governorate = "Cairo", ListingType = ListingType.Swap, CashTopUp = 100m, Status = ListingStatus.Active };
            var proposerListing = new Listing { Id = Guid.NewGuid(), OwnerId = proposerId, CategoryId = catId, Title = "Camera", Governorate = "Giza", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            store.Listings.AddRange(new[] { ownerListing, proposerListing });

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var swapService = new SwapService(uow, new FeeCalculator(), notificationService, time);
            var swapOrderService = new SwapOrderService(uow, lifecycleService, notificationService, walletService, time);

            var propRes = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = ownerListing.Id,
                OfferedListingId = proposerListing.Id,
                CashTopUpOffered = 100m
            }, proposerId);
            Assert.True(propRes.IsSuccess);

            var acceptRes = await swapService.AcceptProposalAsync(propRes.Value, ownerId);
            Assert.True(acceptRes.IsSuccess);
            var orderId = acceptRes.Value;
            var order = store.Orders.Single(o => o.Id == orderId);
            Assert.Equal(PaymentMethod.Wallet, order.PaymentMethod);
            Assert.Equal(OrderStatus.AwaitingConfirmation, order.Status);

            // Proposer sees amount due 130 (30 fee + 100 price difference) and shortfall 80
            var proposerCtx = await swapOrderService.GetSwapOrderConfirmContextAsync(orderId, proposerId);
            Assert.True(proposerCtx.IsSuccess);
            Assert.Equal(130m, proposerCtx.Value.TotalAmountToPay);
            Assert.Equal(50m, proposerCtx.Value.WalletBalance);
            Assert.Equal(80m, proposerCtx.Value.Shortfall);
            Assert.False(proposerCtx.Value.HasSufficientFunds);

            // Owner sees amount due 30 and price difference to receive 100
            var ownerCtx = await swapOrderService.GetSwapOrderConfirmContextAsync(orderId, ownerId);
            Assert.True(ownerCtx.IsSuccess);
            Assert.Equal(30m, ownerCtx.Value.TotalAmountToPay);
            Assert.Equal(100m, ownerCtx.Value.TotalAmountToReceive);
            Assert.True(ownerCtx.Value.HasSufficientFunds);

            // Reject non-wallet payment methods on swap confirmation
            foreach (var disallowed in new[] { PaymentMethod.CashOnDelivery, PaymentMethod.OnlineSimulated })
            {
                var badConfirm = await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto
                {
                    OrderId = orderId,
                    DeliveryAddressId = ownerAddr.Id,
                    PaymentMethod = disallowed
                }, ownerId);
                Assert.False(badConfirm.IsSuccess);
                Assert.Equal(ErrorCode.ValidationError, badConfirm.ErrorCode);
                Assert.Equal(100m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            }

            // Proposer with insufficient funds cannot confirm
            var failProposerConfirm = await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto
            {
                OrderId = orderId,
                DeliveryAddressId = proposerAddr.Id
            }, proposerId);
            Assert.False(failProposerConfirm.IsSuccess);
            Assert.Equal(50m, store.Wallets.Single(w => w.UserId == proposerId).Balance);
            Assert.False(order.OrderParties.Single(p => p.UserId == proposerId).DetailsConfirmed);

            // Proposer tops up 80 -> 130 (creates no order change), then confirms & pays 130
            var topUp = await walletService.TopUpFromCardAsync(proposerId, new WalletCardOperationDto
            {
                TestCardId = TestCardCatalog.DefaultApprovedCardId,
                Amount = 80m,
                IdempotencyKey = "swap-topup-80"
            });
            Assert.True(topUp.IsSuccess);
            Assert.Equal(130m, topUp.Value.NewBalance);

            var propConfirm = await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto
            {
                OrderId = orderId,
                DeliveryAddressId = proposerAddr.Id
            }, proposerId);
            Assert.True(propConfirm.IsSuccess);
            Assert.Equal(0m, store.Wallets.Single(w => w.UserId == proposerId).Balance);
            // Still AwaitingConfirmation because Owner has not paid/confirmed yet
            Assert.Equal(OrderStatus.AwaitingConfirmation, order.Status);

            // Retrying proposer confirmation does not double-debit
            var propRetry = await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto
            {
                OrderId = orderId,
                DeliveryAddressId = proposerAddr.Id
            }, proposerId);
            Assert.True(propRetry.IsSuccess);
            Assert.Single(store.WalletTransactions, t => t.OrderId == orderId && t.Type == WalletTransactionType.PurchasePayment);

            // Owner confirms -> pays 30 -> balance 70, order moves to Confirmed & Paid
            var ownerConfirm = await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto
            {
                OrderId = orderId,
                DeliveryAddressId = ownerAddr.Id
            }, ownerId);
            Assert.True(ownerConfirm.IsSuccess);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            Assert.Equal(OrderStatus.Confirmed, order.Status);
            Assert.Equal(PaymentStatus.Paid, order.PaymentStatus);

            // Ship -> Deliver -> Both confirm receipt -> Completed -> Owner credited 100 price difference
            Assert.True((await lifecycleService.TransitionStatusAsync(orderId, OrderStatus.Shipped, adminId, "Admin", courierName: "Bosta", trackingNumber: "SWP-1")).IsSuccess);
            Assert.True((await lifecycleService.TransitionStatusAsync(orderId, OrderStatus.Delivered, adminId, "Admin")).IsSuccess);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == ownerId).Balance);

            Assert.True((await swapOrderService.ConfirmSwapReceiptAsync(orderId, proposerId)).IsSuccess);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == ownerId).Balance); // Not completed until both confirm

            Assert.True((await swapOrderService.ConfirmSwapReceiptAsync(orderId, ownerId)).IsSuccess);
            Assert.Equal(OrderStatus.Completed, order.Status);
            Assert.Equal(ListingStatus.Swapped, ownerListing.Status);
            Assert.Equal(ListingStatus.Swapped, proposerListing.Status);
            Assert.Equal(170m, store.Wallets.Single(w => w.UserId == ownerId).Balance); // 70 + 100 price difference
        }

        [Fact]
        public async Task SwapCancellation_RefundsOnlyParticipantsWhoActuallyPaid_PartialAndFull()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 16, 0, 0, TimeSpan.Zero));
            store.FeeSettings = new FeeSettings { Id = 1, SaleCommissionPercent = 10m, ShippingFee = 60m, SwapFeePerParty = 30m };

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var catId = Guid.NewGuid();

            store.Users.Add(new ApplicationUser { Id = ownerId, FullName = "Owner" });
            store.Users.Add(new ApplicationUser { Id = proposerId, FullName = "Proposer" });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 100m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 200m });

            var ownerAddr = new Address { Id = Guid.NewGuid(), UserId = ownerId, Label = "H1", Street = "S1", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01011111111" };
            var proposerAddr = new Address { Id = Guid.NewGuid(), UserId = proposerId, Label = "H2", Street = "S2", City = "Giza", Governorate = "Giza", PhoneNumber = "01022222222" };
            store.Addresses.AddRange(new[] { ownerAddr, proposerAddr });

            var ownerListing = new Listing { Id = Guid.NewGuid(), OwnerId = ownerId, CategoryId = catId, Title = "Watch", Governorate = "Cairo", ListingType = ListingType.Swap, CashTopUp = 100m, Status = ListingStatus.Active };
            var proposerListing = new Listing { Id = Guid.NewGuid(), OwnerId = proposerId, CategoryId = catId, Title = "Tablet", Governorate = "Giza", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            store.Listings.AddRange(new[] { ownerListing, proposerListing });

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var swapService = new SwapService(uow, new FeeCalculator(), notificationService, time);
            var swapOrderService = new SwapOrderService(uow, lifecycleService, notificationService, walletService, time);

            // Case 1: Only Proposer paid 130; Owner did not confirm yet; Swap cancelled
            var p1 = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto { TargetListingId = ownerListing.Id, OfferedListingId = proposerListing.Id, CashTopUpOffered = 100m }, proposerId);
            var o1 = await swapService.AcceptProposalAsync(p1.Value, ownerId);
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = o1.Value, DeliveryAddressId = proposerAddr.Id }, proposerId)).IsSuccess);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == proposerId).Balance);
            Assert.Equal(100m, store.Wallets.Single(w => w.UserId == ownerId).Balance);

            var cancelPartial = await swapOrderService.CancelSwapOrderAsync(o1.Value, ownerId, "Changed my mind");
            Assert.True(cancelPartial.IsSuccess);
            Assert.Equal(200m, store.Wallets.Single(w => w.UserId == proposerId).Balance); // 130 refunded
            Assert.Equal(100m, store.Wallets.Single(w => w.UserId == ownerId).Balance);    // 0 refunded (never paid)
            Assert.Equal(ListingStatus.Active, ownerListing.Status);
            Assert.Equal(ListingStatus.Active, proposerListing.Status);

            // Repeated cancellation does not duplicate refund
            Assert.False((await swapOrderService.CancelSwapOrderAsync(o1.Value, proposerId, "Again")).IsSuccess);
            Assert.Equal(200m, store.Wallets.Single(w => w.UserId == proposerId).Balance);

            // Case 2: Both paid (Proposer 130, Owner 30); Swap cancelled before completion
            var p2 = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto { TargetListingId = ownerListing.Id, OfferedListingId = proposerListing.Id, CashTopUpOffered = 100m }, proposerId);
            var o2 = await swapService.AcceptProposalAsync(p2.Value, ownerId);
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = o2.Value, DeliveryAddressId = proposerAddr.Id }, proposerId)).IsSuccess);
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = o2.Value, DeliveryAddressId = ownerAddr.Id }, ownerId)).IsSuccess);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == proposerId).Balance);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == ownerId).Balance);

            var cancelBoth = await swapOrderService.CancelSwapOrderAsync(o2.Value, proposerId, "Both paid cancel");
            Assert.True(cancelBoth.IsSuccess);
            Assert.Equal(200m, store.Wallets.Single(w => w.UserId == proposerId).Balance); // 130 refunded
            Assert.Equal(100m, store.Wallets.Single(w => w.UserId == ownerId).Balance);    // 30 refunded
            Assert.Equal(ListingStatus.Active, ownerListing.Status);
            Assert.Equal(ListingStatus.Active, proposerListing.Status);
        }

        [Fact]
        public void CheckoutAndSwapConfirmViews_ContainNoPaymentMethodSelectionOrCardFields_AndLabelPriceDifference()
        {
            var dir = new System.IO.DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "SwapIt.PL")))
                dir = dir.Parent;
            Assert.NotNull(dir);

            var plDir = System.IO.Path.Combine(dir!.FullName, "SwapIt.PL");
            var checkoutHtml = System.IO.File.ReadAllText(System.IO.Path.Combine(plDir, "Views", "Orders", "Checkout.cshtml"));
            var confirmHtml = System.IO.File.ReadAllText(System.IO.Path.Combine(plDir, "Views", "SwapOrders", "Confirm.cshtml"));

            foreach (var forbidden in new[] { "CashOnDelivery", "OnlineSimulated", "CardNumber", "CardCvv", "CardExpiry", "Simulated Online Card", "Cash on Delivery" })
            {
                Assert.DoesNotContain(forbidden, checkoutHtml, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(forbidden, confirmHtml, StringComparison.OrdinalIgnoreCase);
            }

            Assert.Contains("Pay with Wallet", checkoutHtml, StringComparison.Ordinal);
            Assert.Contains("Top Up Wallet", checkoutHtml, StringComparison.Ordinal);
            Assert.Contains("Price difference", confirmHtml, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Top Up Wallet", confirmHtml, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SwapPriceDifference_OwnerPays500_DebitsOwnerAtConfirm_CreditsProposerAtCompletion_AndRefundsOnCancel()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 18, 0, 0, TimeSpan.Zero));
            store.FeeSettings = new FeeSettings { Id = 1, SaleCommissionPercent = 10m, ShippingFee = 60m, SwapFeePerParty = 30m };

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var adminId = Guid.NewGuid();
            var catId = Guid.NewGuid();

            store.Users.Add(new ApplicationUser { Id = ownerId, FullName = "Owner" });
            store.Users.Add(new ApplicationUser { Id = proposerId, FullName = "Proposer" });
            store.Users.Add(new ApplicationUser { Id = adminId, FullName = "Admin" });
            store.Categories.Add(new Category { Id = catId, Name = "Electronics", IsActive = true });

            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 100m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 200m });

            var ownerAddr = new Address { Id = Guid.NewGuid(), UserId = ownerId, Label = "Home", Street = "1 Owner St", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01011111111" };
            var proposerAddr = new Address { Id = Guid.NewGuid(), UserId = proposerId, Label = "Home", Street = "2 Proposer St", City = "Giza", Governorate = "Giza", PhoneNumber = "01022222222" };
            store.Addresses.AddRange(new[] { ownerAddr, proposerAddr });

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var swapService = new SwapService(uow, new FeeCalculator(), notificationService, time);
            var swapOrderService = new SwapOrderService(uow, lifecycleService, notificationService, walletService, time);
            var listingService = new ListingService(uow, new FakeFileStorage(), notificationService, time);

            // Creating with OwnerPays requires positive amount (> 0)
            var invalidCreate = await listingService.CreateAsync(ownerId, new CreateListingDto
            {
                Title = "Mechanical Keyboard",
                Description = "Compact mechanical keyboard in great condition.",
                CategoryId = catId,
                Condition = ItemCondition.LikeNew,
                Governorate = "Cairo",
                ListingType = ListingType.Swap,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerPays,
                CashTopUp = 0m,
                Images = new() { new SwapIt.BLL.DTOs.Common.FileUploadDto { FileName = "kb.jpg", ContentType = "image/jpeg", Length = 10 } }
            });
            Assert.False(invalidCreate.IsSuccess);

            var createRes = await listingService.CreateAsync(ownerId, new CreateListingDto
            {
                Title = "Mechanical Keyboard",
                Description = "Compact mechanical keyboard in great condition.",
                CategoryId = catId,
                Condition = ItemCondition.LikeNew,
                Governorate = "Cairo",
                ListingType = ListingType.Swap,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerPays,
                CashTopUp = 500m,
                Images = new() { new SwapIt.BLL.DTOs.Common.FileUploadDto { FileName = "kb.jpg", ContentType = "image/jpeg", Length = 10 } }
            });
            Assert.True(createRes.IsSuccess);

            var ownerListing = store.Listings.Single(l => l.Id == createRes.Data);
            Assert.Equal(PriceDifferenceDirection.OwnerPays, ownerListing.PriceDifferenceDirection);
            Assert.Equal(500m, ownerListing.CashTopUp);

            var proposerListing = new Listing { Id = Guid.NewGuid(), OwnerId = proposerId, CategoryId = catId, Title = "Noise Cancelling Headphones", Governorate = "Giza", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            store.Listings.Add(proposerListing);

            // Proposal context reflects OwnerPays 500
            var proposeCtx = await swapService.GetProposalContextAsync(ownerListing.Id, proposerId);
            Assert.True(proposeCtx.IsSuccess);
            Assert.Equal(PriceDifferenceDirection.OwnerPays, proposeCtx.Value.TargetPriceDifferenceDirection);
            Assert.Equal(500m, proposeCtx.Value.TargetCashTopUpRequested);

            var prop1 = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = ownerListing.Id,
                OfferedListingId = proposerListing.Id,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerPays,
                CashTopUpOffered = 500m
            }, proposerId);
            Assert.True(prop1.IsSuccess);

            var order1Res = await swapService.AcceptProposalAsync(prop1.Value, ownerId);
            Assert.True(order1Res.IsSuccess);
            var order1 = store.Orders.Single(o => o.Id == order1Res.Value);
            Assert.Equal(PriceDifferenceDirection.OwnerPays, order1.PriceDifferenceDirection);
            Assert.Equal(500m, order1.CashTopUp);

            // Owner has 100 balance, needs 530 (30 fee + 500 price difference) -> shortfall 430
            var ownerCtx = await swapOrderService.GetSwapOrderConfirmContextAsync(order1.Id, ownerId);
            Assert.True(ownerCtx.IsSuccess);
            Assert.Equal(30m, ownerCtx.Value.SwapPlatformFee);
            Assert.Equal(530m, ownerCtx.Value.TotalAmountToPay);
            Assert.Equal(0m, ownerCtx.Value.TotalAmountToReceive);
            Assert.Equal(430m, ownerCtx.Value.Shortfall);
            Assert.False((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = order1.Id, DeliveryAddressId = ownerAddr.Id }, ownerId)).IsSuccess);

            // Proposer owes only 30 swap fee and expects 500 at completion
            var proposerCtx = await swapOrderService.GetSwapOrderConfirmContextAsync(order1.Id, proposerId);
            Assert.True(proposerCtx.IsSuccess);
            Assert.Equal(30m, proposerCtx.Value.SwapPlatformFee);
            Assert.Equal(30m, proposerCtx.Value.TotalAmountToPay);
            Assert.Equal(500m, proposerCtx.Value.TotalAmountToReceive);
            Assert.Equal(-500m, proposerCtx.Value.CashTopUp);

            // Top up Owner +500 -> 600; Owner confirms -> debited 530 (balance 70), Proposer not yet confirmed
            await walletService.TopUpFromCardAsync(ownerId, new WalletCardOperationDto { TestCardId = TestCardCatalog.DefaultApprovedCardId, Amount = 500m, IdempotencyKey = "owner-topup-500" });
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = order1.Id, DeliveryAddressId = ownerAddr.Id }, ownerId)).IsSuccess);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            Assert.Equal(OrderStatus.AwaitingConfirmation, order1.Status);

            // Partial cancellation (only Owner paid 530): refund Owner 530 -> 600, Proposer stays 200
            Assert.True((await swapOrderService.CancelSwapOrderAsync(order1.Id, proposerId, "Changed mind")).IsSuccess);
            Assert.Equal(600m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            Assert.Equal(200m, store.Wallets.Single(w => w.UserId == proposerId).Balance);

            // New swap through full completion -> Owner debited 530, Proposer debited 30 -> at Completed, Proposer credited 500!
            var prop2 = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = ownerListing.Id,
                OfferedListingId = proposerListing.Id,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerPays,
                CashTopUpOffered = 500m
            }, proposerId);
            var order2Res = await swapService.AcceptProposalAsync(prop2.Value, ownerId);
            var order2 = store.Orders.Single(o => o.Id == order2Res.Value);

            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = order2.Id, DeliveryAddressId = ownerAddr.Id }, ownerId)).IsSuccess);
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = order2.Id, DeliveryAddressId = proposerAddr.Id }, proposerId)).IsSuccess);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == ownerId).Balance);      // 600 - 530
            Assert.Equal(170m, store.Wallets.Single(w => w.UserId == proposerId).Balance); // 200 - 30
            Assert.Equal(OrderStatus.Confirmed, order2.Status);

            Assert.True((await lifecycleService.TransitionStatusAsync(order2.Id, OrderStatus.Shipped, adminId, "Admin", courierName: "Bosta", trackingNumber: "OP-500")).IsSuccess);
            Assert.True((await lifecycleService.TransitionStatusAsync(order2.Id, OrderStatus.Delivered, adminId, "Admin")).IsSuccess);
            Assert.Equal(170m, store.Wallets.Single(w => w.UserId == proposerId).Balance); // Not credited until Completed

            Assert.True((await swapOrderService.ConfirmSwapReceiptAsync(order2.Id, ownerId)).IsSuccess);
            Assert.Equal(170m, store.Wallets.Single(w => w.UserId == proposerId).Balance);

            Assert.True((await swapOrderService.ConfirmSwapReceiptAsync(order2.Id, proposerId)).IsSuccess);
            Assert.Equal(OrderStatus.Completed, order2.Status);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            Assert.Equal(670m, store.Wallets.Single(w => w.UserId == proposerId).Balance); // 170 + 500 price difference
            Assert.Equal(60m, RevenueCalculator.CalculatePlatformRevenue(order2)); // Separate 30 + 30 swap fees only

            // Cancel test when BOTH paid under OwnerPays (530 Owner, 30 Proposer) -> both refunded exact amounts
            var ownerListing2 = new Listing { Id = Guid.NewGuid(), OwnerId = ownerId, CategoryId = catId, Title = "Monitor", Governorate = "Cairo", ListingType = ListingType.Swap, PriceDifferenceDirection = PriceDifferenceDirection.OwnerPays, CashTopUp = 500m, Status = ListingStatus.Active };
            var proposerListing2 = new Listing { Id = Guid.NewGuid(), OwnerId = proposerId, CategoryId = catId, Title = "GPU", Governorate = "Giza", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            store.Listings.AddRange(new[] { ownerListing2, proposerListing2 });
            await walletService.TopUpFromCardAsync(ownerId, new WalletCardOperationDto { TestCardId = TestCardCatalog.DefaultApprovedCardId, Amount = 530m, IdempotencyKey = "owner-topup-530" });
            // Owner has 600, Proposer has 670
            var prop3 = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto { TargetListingId = ownerListing2.Id, OfferedListingId = proposerListing2.Id, PriceDifferenceDirection = PriceDifferenceDirection.OwnerPays, CashTopUpOffered = 500m }, proposerId);
            var order3Res = await swapService.AcceptProposalAsync(prop3.Value, ownerId);
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = order3Res.Value, DeliveryAddressId = ownerAddr.Id }, ownerId)).IsSuccess);
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = order3Res.Value, DeliveryAddressId = proposerAddr.Id }, proposerId)).IsSuccess);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            Assert.Equal(640m, store.Wallets.Single(w => w.UserId == proposerId).Balance);

            Assert.True((await swapOrderService.CancelSwapOrderAsync(order3Res.Value, ownerId, "Both paid OwnerPays cancel")).IsSuccess);
            Assert.Equal(600m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            Assert.Equal(670m, store.Wallets.Single(w => w.UserId == proposerId).Balance);
        }

        [Fact]
        public async Task SwapPriceDifference_OwnerReceives500_PreservesLegacyListings_DebitsProposer_CreditsOwner_AndRefundsOnCancel()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 19, 0, 0, TimeSpan.Zero));
            store.FeeSettings = new FeeSettings { Id = 1, SaleCommissionPercent = 10m, ShippingFee = 60m, SwapFeePerParty = 30m };

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var adminId = Guid.NewGuid();
            var catId = Guid.NewGuid();

            store.Users.Add(new ApplicationUser { Id = ownerId, FullName = "Owner" });
            store.Users.Add(new ApplicationUser { Id = proposerId, FullName = "Proposer" });
            store.Users.Add(new ApplicationUser { Id = adminId, FullName = "Admin" });
            store.Categories.Add(new Category { Id = catId, Name = "Phones", IsActive = true });

            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 100m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 600m });

            var ownerAddr = new Address { Id = Guid.NewGuid(), UserId = ownerId, Label = "Home", Street = "1 Owner St", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01011111111" };
            var proposerAddr = new Address { Id = Guid.NewGuid(), UserId = proposerId, Label = "Home", Street = "2 Proposer St", City = "Giza", Governorate = "Giza", PhoneNumber = "01022222222" };
            store.Addresses.AddRange(new[] { ownerAddr, proposerAddr });

            // Existing legacy listing: CashTopUp = 500m and null PriceDifferenceDirection must preserve OwnerReceives
            var legacyListing = new Listing { Id = Guid.NewGuid(), OwnerId = ownerId, CategoryId = catId, Title = "iPhone 15", Description = "Well maintained phone with box.", Governorate = "Cairo", ListingType = ListingType.Swap, CashTopUp = 500m, PriceDifferenceDirection = null, Status = ListingStatus.Active };
            legacyListing.ListingImages.Add(new ListingImage { Id = Guid.NewGuid(), ListingId = legacyListing.Id, ImagePath = "/img/p.jpg", IsCover = true, SortOrder = 1 });
            var proposerListing = new Listing { Id = Guid.NewGuid(), OwnerId = proposerId, CategoryId = catId, Title = "Pixel 8", Governorate = "Giza", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            store.Listings.AddRange(new[] { legacyListing, proposerListing });

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var swapService = new SwapService(uow, new FeeCalculator(), notificationService, time);
            var swapOrderService = new SwapOrderService(uow, lifecycleService, notificationService, walletService, time);
            var listingService = new ListingService(uow, new FakeFileStorage(), notificationService, time);

            // Legacy listing loads in Edit/Details as OwnerReceives 500
            var detailsRes = await listingService.GetDetailsAsync(legacyListing.Id, ownerId);
            Assert.True(detailsRes.IsSuccess);
            Assert.Equal(PriceDifferenceDirection.OwnerReceives, detailsRes.Value.PriceDifferenceDirection);
            Assert.Equal(500m, detailsRes.Value.CashTopUp);

            // Editing listing direction from OwnerReceives -> No price difference -> back to OwnerReceives 500 works cleanly
            var updateNone = await listingService.UpdateAsync(ownerId, legacyListing.Id, new UpdateListingDto
            {
                Title = legacyListing.Title,
                Description = legacyListing.Description,
                CategoryId = catId,
                Condition = ItemCondition.Good,
                Governorate = "Cairo",
                ListingType = ListingType.Swap,
                PriceDifferenceDirection = PriceDifferenceDirection.None,
                CashTopUp = 0m,
                KeepImageIds = new() { legacyListing.ListingImages.First().Id }
            });
            Assert.True(updateNone.IsSuccess);
            Assert.Equal(PriceDifferenceDirection.None, legacyListing.PriceDifferenceDirection);
            Assert.Equal(0m, legacyListing.CashTopUp);

            var updateReceive500 = await listingService.UpdateAsync(ownerId, legacyListing.Id, new UpdateListingDto
            {
                Title = legacyListing.Title,
                Description = legacyListing.Description,
                CategoryId = catId,
                Condition = ItemCondition.Good,
                Governorate = "Cairo",
                ListingType = ListingType.Swap,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerReceives,
                CashTopUp = 500m,
                KeepImageIds = new() { legacyListing.ListingImages.First().Id }
            });
            Assert.True(updateReceive500.IsSuccess);
            Assert.Equal(PriceDifferenceDirection.OwnerReceives, legacyListing.PriceDifferenceDirection);
            Assert.Equal(500m, legacyListing.CashTopUp);

            var propRes = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = legacyListing.Id,
                OfferedListingId = proposerListing.Id,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerReceives,
                CashTopUpOffered = 500m
            }, proposerId);
            Assert.True(propRes.IsSuccess);

            var orderRes = await swapService.AcceptProposalAsync(propRes.Value, ownerId);
            Assert.True(orderRes.IsSuccess);
            var orderId = orderRes.Value;

            // Proposer debited 530 (30 fee + 500 difference), Owner debited 30 (fee only)
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = orderId, DeliveryAddressId = proposerAddr.Id }, proposerId)).IsSuccess);
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = orderId, DeliveryAddressId = ownerAddr.Id }, ownerId)).IsSuccess);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == proposerId).Balance); // 600 - 530
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == ownerId).Balance);    // 100 - 30

            Assert.True((await lifecycleService.TransitionStatusAsync(orderId, OrderStatus.Shipped, adminId, "Admin", courierName: "Bosta", trackingNumber: "OR-500")).IsSuccess);
            Assert.True((await lifecycleService.TransitionStatusAsync(orderId, OrderStatus.Delivered, adminId, "Admin")).IsSuccess);
            Assert.True((await swapOrderService.ConfirmSwapReceiptAsync(orderId, proposerId)).IsSuccess);
            Assert.True((await swapOrderService.ConfirmSwapReceiptAsync(orderId, ownerId)).IsSuccess);

            // At completion: Owner credited EGP 500 (70 -> 570), Proposer stays 70
            Assert.Equal(570m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            Assert.Equal(70m, store.Wallets.Single(w => w.UserId == proposerId).Balance);
        }

        [Fact]
        public void ListingAndSwapForms_IncludeOwnerPriceDifferenceOptionsHelpIconAndPreview()
        {
            var dir = new System.IO.DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "SwapIt.PL")))
                dir = dir.Parent;
            Assert.NotNull(dir);

            var plDir = System.IO.Path.Combine(dir!.FullName, "SwapIt.PL");
            var listingForm = System.IO.File.ReadAllText(System.IO.Path.Combine(plDir, "Views", "Listings", "_ListingForm.cshtml"));
            var listingFormJs = System.IO.File.ReadAllText(System.IO.Path.Combine(plDir, "wwwroot", "js", "listing-form.js"));

            Assert.Contains("No price difference", listingForm, StringComparison.Ordinal);
            Assert.Contains("I will pay the difference", listingForm, StringComparison.Ordinal);
            Assert.Contains("I want to receive the difference", listingForm, StringComparison.Ordinal);
            Assert.Contains("bi-question-circle", listingForm, StringComparison.Ordinal);
            Assert.Contains("priceDifferencePreview", listingForm, StringComparison.Ordinal);
            Assert.Contains("priceDifferencePreviewText", listingFormJs, StringComparison.Ordinal);
        }

        [Fact]
        public void WalletTransaction_IdempotencyKey_EfMaxLengthFitsAllSupportedKeyFormats()
        {
            using var db = CreateQueryOnlyDbContext();
            var entityType = db.Model.FindEntityType(typeof(WalletTransaction));
            Assert.NotNull(entityType);

            var prop = entityType!.FindProperty(nameof(WalletTransaction.IdempotencyKey));
            Assert.NotNull(prop);
            var maxLen = prop!.GetMaxLength();
            Assert.NotNull(maxLen);
            Assert.True(maxLen!.Value >= 200, $"Expected IdempotencyKey max length >= 200, actual {maxLen.Value}");

            var sampleOrderId = Guid.NewGuid();
            var sampleWalletId = Guid.NewGuid();
            var supportedKeys = new[]
            {
                $"ORDER:{sampleOrderId}:PurchasePayment",
                $"ORDER:{sampleOrderId}:Wallet:{sampleWalletId}:PurchasePayment",
                $"ORDER:{sampleOrderId}:Wallet:{sampleWalletId}:SaleProceeds",
                $"ORDER:{sampleOrderId}:Wallet:{sampleWalletId}:Refund",
                Guid.NewGuid().ToString("N")
            };

            foreach (var key in supportedKeys)
            {
                Assert.True(key.Length <= maxLen.Value, $"Key '{key}' ({key.Length} chars) exceeds max length {maxLen.Value}.");
            }
        }

        [Fact]
        public async Task SwapConfirmation_WhenSaveFails_LeavesWalletBalanceAndConfirmationUnchanged()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 22, 0, 0, TimeSpan.Zero));
            store.FeeSettings = new FeeSettings { Id = 1, SaleCommissionPercent = 10m, ShippingFee = 60m, SwapFeePerParty = 30m };

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var catId = Guid.NewGuid();

            store.Users.Add(new ApplicationUser { Id = ownerId, FullName = "Owner" });
            store.Users.Add(new ApplicationUser { Id = proposerId, FullName = "Proposer" });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 200m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 200m });

            var ownerAddr = new Address { Id = Guid.NewGuid(), UserId = ownerId, Label = "Home", Street = "S1", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01011111111" };
            store.Addresses.Add(ownerAddr);

            var ownerListing = new Listing { Id = Guid.NewGuid(), OwnerId = ownerId, CategoryId = catId, Title = "Phone", Governorate = "Cairo", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            var proposerListing = new Listing { Id = Guid.NewGuid(), OwnerId = proposerId, CategoryId = catId, Title = "Tablet", Governorate = "Giza", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            store.Listings.AddRange(new[] { ownerListing, proposerListing });

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var swapService = new SwapService(uow, new FeeCalculator(), notificationService, time);
            var swapOrderService = new SwapOrderService(uow, lifecycleService, notificationService, walletService, time);

            var propRes = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto { TargetListingId = ownerListing.Id, OfferedListingId = proposerListing.Id }, proposerId);
            var orderRes = await swapService.AcceptProposalAsync(propRes.Value, ownerId);
            var order = store.Orders.Single(o => o.Id == orderRes.Value);

            uow.ThrowConcurrencyOnNextSave = true;

            var failConfirm = await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto
            {
                OrderId = order.Id,
                DeliveryAddressId = ownerAddr.Id
            }, ownerId);

            Assert.False(failConfirm.IsSuccess);
            Assert.Equal(ErrorCode.Conflict, failConfirm.ErrorCode);
            Assert.Equal(200m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            Assert.False(order.OrderParties.Single(p => p.UserId == ownerId).DetailsConfirmed);
            Assert.Empty(store.WalletTransactions);
            Assert.Equal(OrderStatus.AwaitingConfirmation, order.Status);
        }

        [Fact]
        public void CourierCatalog_ValidatesApprovedCouriers_AndNormalizesCasing()
        {
            Assert.Equal(new[] { "Bosta", "Aramex", "Mylerz" }, CourierCatalog.ApprovedCouriers);
            Assert.True(CourierCatalog.TryNormalize(" bosta ", out var bosta));
            Assert.Equal("Bosta", bosta);
            Assert.True(CourierCatalog.TryNormalize("Aramex", out _));
            Assert.True(CourierCatalog.TryNormalize("Mylerz", out _));
            Assert.False(CourierCatalog.IsValid("DHL"));
            Assert.False(CourierCatalog.IsValid(""));
            Assert.False(CourierCatalog.IsValid(null));
        }

        [Fact]
        public async Task AdminDispatch_EnforcesApprovedCourierAndTracking_AcrossDispatchAndStatusDropdown_AndPreservesHistorical()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 1, 0, 0, TimeSpan.Zero));
            var adminId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var identity = new FakeIdentityBridge();
            identity.SetAdmin(adminId, true);

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var adminOrderService = new AdminOrderService(uow, lifecycleService, new OrderStateMachine(), auditService, identity, time);

            var confirmedSwap = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-20261204-DISP",
                Type = OrderType.Swap,
                Status = OrderStatus.Confirmed,
                PaymentMethod = PaymentMethod.Wallet,
                PaymentStatus = PaymentStatus.Paid,
                OrderParties = new List<OrderParty>
                {
                    new() { Id = Guid.NewGuid(), UserId = userId, Role = PartyRole.Owner, DetailsConfirmed = true }
                }
            };
            store.Orders.Add(confirmedSwap);

            // Missing courier fails cleanly and leaves Confirmed
            var missingCourier = await adminOrderService.DispatchOrderAsync(adminId, confirmedSwap.Id, "", "TRK-100");
            Assert.False(missingCourier.IsSuccess);
            Assert.Equal(OrderStatus.Confirmed, confirmedSwap.Status);

            // Non-approved courier fails cleanly and leaves Confirmed
            var badCourier = await adminOrderService.DispatchOrderAsync(adminId, confirmedSwap.Id, "UnknownCourier", "TRK-100");
            Assert.False(badCourier.IsSuccess);
            Assert.Equal(OrderStatus.Confirmed, confirmedSwap.Status);

            // Missing tracking fails cleanly and leaves Confirmed
            var missingTracking = await adminOrderService.DispatchOrderAsync(adminId, confirmedSwap.Id, "Bosta", "");
            Assert.False(missingTracking.IsSuccess);
            Assert.Equal(OrderStatus.Confirmed, confirmedSwap.Status);

            // Generic status dropdown cannot bypass courier/tracking checks
            var bypassAttempt = await adminOrderService.UpdateStatusAsync(adminId, confirmedSwap.Id, OrderStatus.Shipped);
            Assert.False(bypassAttempt.IsSuccess);
            Assert.Equal(OrderStatus.Confirmed, confirmedSwap.Status);

            // Valid single-click Dispatch saves courier + tracking and transitions to Shipped in one step
            var dispatchOk = await adminOrderService.DispatchOrderAsync(adminId, confirmedSwap.Id, "aramex", "TRK-991122");
            Assert.True(dispatchOk.IsSuccess);
            Assert.Equal(OrderStatus.Shipped, confirmedSwap.Status);
            Assert.Equal("Aramex", confirmedSwap.CourierName);
            Assert.Equal("TRK-991122", confirmedSwap.TrackingNumber);

            // Historical courier on an already-Shipped order is preserved on view & Mark as Delivered
            var historicalOrder = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-20260101-HIST",
                Type = OrderType.Swap,
                Status = OrderStatus.Shipped,
                PaymentMethod = PaymentMethod.CashOnDelivery,
                CourierName = "LegacyExpress",
                TrackingNumber = "LEG-77"
            };
            store.Orders.Add(historicalOrder);

            var histDetails = await adminOrderService.GetOrderDetailsAsync(adminId, historicalOrder.Id);
            Assert.True(histDetails.IsSuccess);
            Assert.Equal("LegacyExpress", histDetails.Value.CourierName);

            var markDelivered = await adminOrderService.UpdateStatusAsync(adminId, historicalOrder.Id, OrderStatus.Delivered);
            Assert.True(markDelivered.IsSuccess);
            Assert.Equal("LegacyExpress", historicalOrder.CourierName);
        }

        [Fact]
        public async Task UnifiedSwapWorkspace_ReturnsProposalAndOrderStageDetails_IncludingWalletSettlement()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 2, 0, 0, TimeSpan.Zero));
            store.FeeSettings = new FeeSettings { Id = 1, SaleCommissionPercent = 10m, ShippingFee = 60m, SwapFeePerParty = 30m };

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var adminId = Guid.NewGuid();
            var catId = Guid.NewGuid();

            store.Users.Add(new ApplicationUser { Id = ownerId, FullName = "Owner" });
            store.Users.Add(new ApplicationUser { Id = proposerId, FullName = "Proposer" });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 100m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 200m });

            var ownerAddr = new Address { Id = Guid.NewGuid(), UserId = ownerId, Label = "Home", Street = "1 S", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01011111111" };
            var proposerAddr = new Address { Id = Guid.NewGuid(), UserId = proposerId, Label = "Home", Street = "2 S", City = "Giza", Governorate = "Giza", PhoneNumber = "01022222222" };
            store.Addresses.AddRange(new[] { ownerAddr, proposerAddr });

            var ownerListing = new Listing { Id = Guid.NewGuid(), OwnerId = ownerId, CategoryId = catId, Title = "Switch", Governorate = "Cairo", ListingType = ListingType.Swap, PriceDifferenceDirection = PriceDifferenceDirection.OwnerReceives, CashTopUp = 100m, Status = ListingStatus.Active };
            var proposerListing = new Listing { Id = Guid.NewGuid(), OwnerId = proposerId, CategoryId = catId, Title = "3DS", Governorate = "Giza", ListingType = ListingType.Swap, Status = ListingStatus.Active };
            store.Listings.AddRange(new[] { ownerListing, proposerListing });

            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var swapService = new SwapService(uow, new FeeCalculator(), notificationService, time);
            var swapOrderService = new SwapOrderService(uow, lifecycleService, notificationService, walletService, time);

            var propRes = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = ownerListing.Id,
                OfferedListingId = proposerListing.Id,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerReceives,
                CashTopUpOffered = 100m
            }, proposerId);
            Assert.True(propRes.IsSuccess);

            // Proposal stage returns proposal details without order
            var pendingView = await swapService.GetProposalDetailsAsync(propRes.Value, ownerId);
            Assert.True(pendingView.IsSuccess);
            Assert.Null(pendingView.Value.OrderId);
            Assert.Equal(PartyRole.Owner, pendingView.Value.MyRole);

            var orderRes = await swapService.AcceptProposalAsync(propRes.Value, ownerId);
            Assert.True(orderRes.IsSuccess);
            var orderId = orderRes.Value;

            // Once accepted, GetProposalDetailsAsync links straight to the OrderId so proposer transitions automatically
            var acceptedProposalView = await swapService.GetProposalDetailsAsync(propRes.Value, proposerId);
            Assert.True(acceptedProposalView.IsSuccess);
            Assert.Equal(orderId, acceptedProposalView.Value.OrderId);

            // Both confirm & pay -> Admin ships & delivers -> Both confirm receipt
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = orderId, DeliveryAddressId = ownerAddr.Id }, ownerId)).IsSuccess);
            Assert.True((await swapOrderService.ConfirmSwapOrderDetailsAsync(new ConfirmSwapOrderDto { OrderId = orderId, DeliveryAddressId = proposerAddr.Id }, proposerId)).IsSuccess);
            Assert.True((await lifecycleService.TransitionStatusAsync(orderId, OrderStatus.Shipped, adminId, "Admin", courierName: "Mylerz", trackingNumber: "MYL-1")).IsSuccess);
            Assert.True((await lifecycleService.TransitionStatusAsync(orderId, OrderStatus.Delivered, adminId, "Admin")).IsSuccess);
            Assert.True((await swapOrderService.ConfirmSwapReceiptAsync(orderId, proposerId)).IsSuccess);
            Assert.True((await swapOrderService.ConfirmSwapReceiptAsync(orderId, ownerId)).IsSuccess);

            var ownerDone = await swapOrderService.GetSwapOrderDetailsAsync(orderId, ownerId);
            Assert.True(ownerDone.IsSuccess);
            Assert.Equal(OrderStatus.Completed, ownerDone.Value.Status);
            Assert.Equal(30m, ownerDone.Value.WalletPaidAmount);
            Assert.Equal(100m, ownerDone.Value.WalletCreditedAmount);
            Assert.Equal(0m, ownerDone.Value.WalletRefundedAmount);
            Assert.Equal("Mylerz", ownerDone.Value.CourierName);
            Assert.Equal("MYL-1", ownerDone.Value.TrackingNumber);

            var proposerDone = await swapOrderService.GetSwapOrderDetailsAsync(orderId, proposerId);
            Assert.True(proposerDone.IsSuccess);
            Assert.Equal(130m, proposerDone.Value.WalletPaidAmount);
            Assert.Equal(0m, proposerDone.Value.WalletCreditedAmount);
        }

        [Fact]
        public void UnifiedSwapWorkspaceAndAdminDetailsViews_ContainRequiredLabelsAndControls()
        {
            var dir = new System.IO.DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "SwapIt.PL")))
                dir = dir.Parent;
            Assert.NotNull(dir);

            var plDir = System.IO.Path.Combine(dir!.FullName, "SwapIt.PL");
            var workspaceHtml = System.IO.File.ReadAllText(System.IO.Path.Combine(plDir, "Views", "Swaps", "Workspace.cshtml"));
            var adminDetailsHtml = System.IO.File.ReadAllText(System.IO.Path.Combine(plDir, "Areas", "Admin", "Views", "Orders", "Details.cshtml"));

            Assert.Contains("Pay with Wallet &amp; Confirm", workspaceHtml, StringComparison.Ordinal);
            Assert.Contains("Both participants have paid. Waiting for dispatch.", workspaceHtml, StringComparison.Ordinal);
            Assert.Contains("Confirm Receipt", workspaceHtml, StringComparison.Ordinal);
            Assert.Contains("Address and payment confirmed:", workspaceHtml, StringComparison.Ordinal);
            Assert.Contains("Item received:", workspaceHtml, StringComparison.Ordinal);
            Assert.DoesNotContain("CashOnDelivery", workspaceHtml, StringComparison.OrdinalIgnoreCase);

            Assert.Contains("Select courier", adminDetailsHtml, StringComparison.Ordinal);
            Assert.Contains("Save &amp; Mark as Shipped", adminDetailsHtml, StringComparison.Ordinal);
            Assert.Contains("Mark as Delivered", adminDetailsHtml, StringComparison.Ordinal);
            Assert.Contains("Orders cannot be manually marked as Completed by admin", adminDetailsHtml, StringComparison.Ordinal);
            Assert.DoesNotContain("Pending dispatch", workspaceHtml, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaleCheckout_ClosesCompetingPendingSwapProposals_AndSellerRejectOrBuyerCancelRefundsAndReleasesListing()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero));
            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var saleOrderService = new SaleOrderService(uow, new FeeCalculator(), lifecycleService, notificationService, walletService, time);
            var swapService = new SwapService(uow, new FeeCalculator(), notificationService, time);

            var sellerId = Guid.NewGuid();
            var buyerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var catId = Guid.NewGuid();

            store.Users.Add(new ApplicationUser { Id = sellerId, FullName = "Seller" });
            store.Users.Add(new ApplicationUser { Id = buyerId, FullName = "Buyer" });
            store.Users.Add(new ApplicationUser { Id = proposerId, FullName = "Proposer" });
            store.Categories.Add(new Category { Id = catId, Name = "Tech", IsActive = true });

            var buyerAddr = new Address { Id = Guid.NewGuid(), UserId = buyerId, Label = "Home", Street = "10 Nile St", City = "Cairo", Governorate = "Cairo", PhoneNumber = "01012345678" };
            store.Addresses.Add(buyerAddr);
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = buyerId, Balance = 2000m });

            var bothListing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = sellerId,
                CategoryId = catId,
                Title = "Mechanical Keyboard",
                Condition = ItemCondition.LikeNew,
                Governorate = "Cairo",
                ListingType = ListingType.Both,
                Price = 1000m,
                AcceptAnyCategory = true,
                Status = ListingStatus.Active
            };
            var offeredListing = new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = proposerId,
                CategoryId = catId,
                Title = "Gaming Mouse",
                Condition = ItemCondition.Good,
                Governorate = "Giza",
                ListingType = ListingType.Swap,
                Status = ListingStatus.Active
            };
            store.Listings.AddRange(new[] { bothListing, offeredListing });

            // Proposer sends a swap proposal -> Both listings remain Active
            var propRes = await swapService.ProposeSwapAsync(new SubmitSwapProposalDto
            {
                TargetListingId = bothListing.Id,
                OfferedListingId = offeredListing.Id
            }, proposerId);
            Assert.True(propRes.IsSuccess);
            Assert.Equal(ListingStatus.Active, bothListing.Status);

            // Buyer purchases via Buy Now -> Reserves listing, debits 1,060, AND closes competing pending proposal
            var placeRes = await saleOrderService.PlaceOrderAsync(new PlaceSaleOrderDto
            {
                ListingId = bothListing.Id,
                DeliveryAddressId = buyerAddr.Id,
                PaymentMethod = PaymentMethod.Wallet
            }, buyerId);
            Assert.True(placeRes.IsSuccess);
            Assert.Equal(ListingStatus.Reserved, bothListing.Status);
            Assert.Equal(940m, store.Wallets.Single(w => w.UserId == buyerId).Balance);

            var closedProposal = store.SwapProposals.Single(p => p.Id == propRes.Value);
            Assert.Equal(ProposalStatus.Closed, closedProposal.Status);

            // Seller cannot accept the now-closed competing swap proposal
            var acceptAfterSale = await swapService.AcceptProposalAsync(closedProposal.Id, sellerId);
            Assert.False(acceptAfterSale.IsSuccess);

            // Seller rejects sale order -> Buyer receives full 1,060 refund (incl. shipping) and listing returns Active
            var rejectRes = await saleOrderService.SellerRejectOrderAsync(placeRes.Value.OrderId, sellerId, "Out of stock");
            Assert.True(rejectRes.IsSuccess);
            Assert.Equal(2000m, store.Wallets.Single(w => w.UserId == buyerId).Balance);
            Assert.Equal(ListingStatus.Active, bothListing.Status);
        }

        [Fact]
        public async Task Admin_CannotManuallyCompleteOrder_OrOverrideWalletPaymentStatus_AndPaymentStatusDerivedFromLedger()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 9, 30, 0, TimeSpan.Zero));
            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var identity = new FakeIdentityBridge();
            var stateMachine = new OrderStateMachine();
            var lifecycleService = new OrderLifecycleService(uow, stateMachine, notificationService, auditService, time);
            var adminOrderService = new AdminOrderService(uow, lifecycleService, stateMachine, auditService, identity, time);

            var adminId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            identity.SetAdmin(adminId, true);

            store.Users.Add(new ApplicationUser { Id = ownerId, FullName = "Owner" });
            store.Users.Add(new ApplicationUser { Id = proposerId, FullName = "Proposer" });

            var ownerWallet = new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 970m };
            store.Wallets.Add(ownerWallet);

            var deliveredSwap = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-ADMIN-LOCK-1",
                Type = OrderType.Swap,
                Status = OrderStatus.Delivered,
                PaymentMethod = PaymentMethod.Wallet,
                PaymentStatus = PaymentStatus.Unpaid, // Deliberately stale to prove ledger derivation works
                CashTopUp = 500m,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerPays,
                OrderParties = new List<OrderParty>
                {
                    new() { Id = Guid.NewGuid(), UserId = ownerId, Role = PartyRole.Owner, PlatformFee = 30m, AmountToPay = 530m, DetailsConfirmed = true, ReceiptConfirmed = false },
                    new() { Id = Guid.NewGuid(), UserId = proposerId, Role = PartyRole.Proposer, PlatformFee = 30m, AmountToPay = 30m, AmountToReceive = 500m, DetailsConfirmed = true, ReceiptConfirmed = false }
                }
            };
            store.Orders.Add(deliveredSwap);

            // Only 1 of 2 wallet payments recorded -> derived PaymentStatus must be Unpaid with "Partial" ledger summary
            store.WalletTransactions.Add(new WalletTransaction
            {
                Id = Guid.NewGuid(),
                WalletId = ownerWallet.Id,
                OrderId = deliveredSwap.Id,
                Type = WalletTransactionType.PurchasePayment,
                Status = WalletTransactionStatus.Succeeded,
                Amount = 530m,
                BalanceAfter = 970m,
                IdempotencyKey = $"ORDER:{deliveredSwap.Id}:Wallet:{ownerWallet.Id}:PurchasePayment"
            });

            var detailsPartial = await adminOrderService.GetOrderDetailsAsync(adminId, deliveredSwap.Id);
            Assert.True(detailsPartial.IsSuccess);
            Assert.True(detailsPartial.Value.IsWalletManagedPayment);
            Assert.Equal(PaymentStatus.Unpaid, detailsPartial.Value.PaymentStatus);
            Assert.Contains("Partial wallet payment", detailsPartial.Value.PaymentLedgerSummary, StringComparison.Ordinal);
            Assert.DoesNotContain(OrderStatus.Completed, detailsPartial.Value.AvailableNextStatuses);

            // Record second party wallet payment -> derived PaymentStatus becomes Paid even with stale Order.PaymentStatus
            var propWallet = new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 70m };
            store.Wallets.Add(propWallet);
            store.WalletTransactions.Add(new WalletTransaction
            {
                Id = Guid.NewGuid(),
                WalletId = propWallet.Id,
                OrderId = deliveredSwap.Id,
                Type = WalletTransactionType.PurchasePayment,
                Status = WalletTransactionStatus.Succeeded,
                Amount = 30m,
                BalanceAfter = 70m,
                IdempotencyKey = $"ORDER:{deliveredSwap.Id}:Wallet:{propWallet.Id}:PurchasePayment"
            });

            var detailsPaid = await adminOrderService.GetOrderDetailsAsync(adminId, deliveredSwap.Id);
            Assert.True(detailsPaid.IsSuccess);
            Assert.Equal(PaymentStatus.Paid, detailsPaid.Value.PaymentStatus);

            // Admin cannot manually mark Delivered swap (or sale) as Completed
            var adminCompleteAttempt = await adminOrderService.UpdateStatusAsync(adminId, deliveredSwap.Id, OrderStatus.Completed);
            Assert.False(adminCompleteAttempt.IsSuccess);
            Assert.Equal(ErrorCode.Unauthorized, adminCompleteAttempt.ErrorCode);
            Assert.Equal(OrderStatus.Delivered, deliveredSwap.Status);

            // Admin cannot override PaymentStatus on Wallet-funded orders
            var adminPaymentOverride = await adminOrderService.UpdatePaymentStatusAsync(adminId, deliveredSwap.Id, PaymentStatus.Paid, "Trying override");
            Assert.False(adminPaymentOverride.IsSuccess);
            Assert.Equal(ErrorCode.InvalidOperation, adminPaymentOverride.ErrorCode);
        }

        [Fact]
        public async Task SwapConcurrentReceiptConfirmation_RetriesConcurrencyConflict_AndCompletesOnceWithoutDuplicateCredit()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 9, 45, 0, TimeSpan.Zero));
            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var swapOrderService = new SwapOrderService(uow, lifecycleService, notificationService, walletService, time);

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            store.Users.Add(new ApplicationUser { Id = ownerId, FullName = "Owner" });
            store.Users.Add(new ApplicationUser { Id = proposerId, FullName = "Proposer" });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 100m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 100m });

            var swapOrder = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-RACE-SWAP",
                Type = OrderType.Swap,
                Status = OrderStatus.Delivered,
                PaymentMethod = PaymentMethod.Wallet,
                PaymentStatus = PaymentStatus.Paid,
                CashTopUp = 400m,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerPays,
                OrderParties = new List<OrderParty>
                {
                    new() { Id = Guid.NewGuid(), UserId = ownerId, Role = PartyRole.Owner, PlatformFee = 30m, AmountToPay = 430m, DetailsConfirmed = true, ReceiptConfirmed = true },
                    new() { Id = Guid.NewGuid(), UserId = proposerId, Role = PartyRole.Proposer, PlatformFee = 30m, AmountToPay = 30m, AmountToReceive = 400m, DetailsConfirmed = true, ReceiptConfirmed = false }
                }
            };
            store.Orders.Add(swapOrder);

            // Simulate concurrent RowVersion conflict on second party's SaveChangesAsync inside TransitionStatusAsync
            uow.ThrowConcurrencyOnNextSave = true;

            var res = await swapOrderService.ConfirmSwapReceiptAsync(swapOrder.Id, proposerId);
            Assert.True(res.IsSuccess);
            Assert.Equal(OrderStatus.Completed, swapOrder.Status);
            Assert.All(swapOrder.OrderParties, p => Assert.True(p.ReceiptConfirmed));
            Assert.Single(store.WalletTransactions, t => t.OrderId == swapOrder.Id && t.Type == WalletTransactionType.SaleProceeds);
            Assert.Equal(500m, store.Wallets.Single(w => w.UserId == proposerId).Balance);
        }

        [Fact]
        public async Task HistoricalCompletedOrders_AllowIdempotentLateReceipt_WithoutChangingOrderStatusListingsOrWallets()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 10, 0, 0, TimeSpan.Zero));
            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var swapOrderService = new SwapOrderService(uow, lifecycleService, notificationService, walletService, time);
            var saleOrderService = new SaleOrderService(uow, new FeeCalculator(), lifecycleService, notificationService, walletService, time);

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            var buyerId = Guid.NewGuid();
            var sellerId = Guid.NewGuid();
            store.Users.AddRange(new[]
            {
                new ApplicationUser { Id = ownerId, FullName = "Abd" },
                new ApplicationUser { Id = proposerId, FullName = "Omar" },
                new ApplicationUser { Id = buyerId, FullName = "Buyer" },
                new ApplicationUser { Id = sellerId, FullName = "Seller" }
            });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 3970m });
            store.Wallets.Add(new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 50970m });

            var swapListingA = new Listing { Id = Guid.NewGuid(), OwnerId = ownerId, Status = ListingStatus.Swapped, Title = "Phone" };
            var swapListingB = new Listing { Id = Guid.NewGuid(), OwnerId = proposerId, Status = ListingStatus.Swapped, Title = "Watch" };
            store.Listings.AddRange(new[] { swapListingA, swapListingB });

            var originalCompletedAt = new DateTime(2026, 12, 4, 0, 26, 58, DateTimeKind.Utc);
            var legacySwap = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-20261203-WKED2",
                Type = OrderType.Swap,
                Status = OrderStatus.Completed,
                PaymentMethod = PaymentMethod.Wallet,
                PaymentStatus = PaymentStatus.Paid,
                CompletedAt = originalCompletedAt,
                OrderItems = new List<OrderItem>
                {
                    new() { Id = Guid.NewGuid(), ListingId = swapListingA.Id, Listing = swapListingA, FromUserId = ownerId, ToUserId = proposerId, TitleSnapshot = "Phone" },
                    new() { Id = Guid.NewGuid(), ListingId = swapListingB.Id, Listing = swapListingB, FromUserId = proposerId, ToUserId = ownerId, TitleSnapshot = "Watch" }
                },
                OrderParties = new List<OrderParty>
                {
                    new() { Id = Guid.NewGuid(), UserId = ownerId, Role = PartyRole.Owner, DetailsConfirmed = true, ReceiptConfirmed = false },
                    new() { Id = Guid.NewGuid(), UserId = proposerId, Role = PartyRole.Proposer, DetailsConfirmed = true, ReceiptConfirmed = false }
                }
            };
            store.Orders.Add(legacySwap);

            // Regular ConfirmReceipt still rejects Completed orders; RecordLateSwapReceiptAsync records acknowledgment cleanly
            Assert.False((await swapOrderService.ConfirmSwapReceiptAsync(legacySwap.Id, proposerId)).IsSuccess);
            Assert.True((await swapOrderService.RecordLateSwapReceiptAsync(legacySwap.Id, proposerId)).IsSuccess);
            Assert.True((await swapOrderService.RecordLateSwapReceiptAsync(legacySwap.Id, proposerId)).IsSuccess); // Idempotent
            Assert.True((await swapOrderService.RecordLateSwapReceiptAsync(legacySwap.Id, ownerId)).IsSuccess);

            Assert.All(legacySwap.OrderParties, p => Assert.True(p.ReceiptConfirmed));
            Assert.Equal(OrderStatus.Completed, legacySwap.Status);
            Assert.Equal(originalCompletedAt, legacySwap.CompletedAt);
            Assert.Equal(ListingStatus.Swapped, swapListingA.Status);
            Assert.Equal(ListingStatus.Swapped, swapListingB.Status);
            Assert.Empty(store.WalletTransactions);
            Assert.Equal(3970m, store.Wallets.Single(w => w.UserId == ownerId).Balance);
            Assert.Equal(50970m, store.Wallets.Single(w => w.UserId == proposerId).Balance);
            Assert.Equal(2, store.StatusHistories.Count(h => h.OrderId == legacySwap.Id));
            Assert.All(store.StatusHistories.Where(h => h.OrderId == legacySwap.Id), h => Assert.Contains("[Late Acknowledgment]", h.Note ?? "", StringComparison.Ordinal));

            // Legacy Completed Sale with missing buyer receipt also works safely
            var legacySale = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-LEGACY-SALE",
                Type = OrderType.Sale,
                Status = OrderStatus.Completed,
                PaymentMethod = PaymentMethod.Wallet,
                PaymentStatus = PaymentStatus.Paid,
                CompletedAt = originalCompletedAt,
                OrderParties = new List<OrderParty>
                {
                    new() { Id = Guid.NewGuid(), UserId = buyerId, Role = PartyRole.Buyer, DetailsConfirmed = true, ReceiptConfirmed = false },
                    new() { Id = Guid.NewGuid(), UserId = sellerId, Role = PartyRole.Seller, DetailsConfirmed = true }
                }
            };
            store.Orders.Add(legacySale);

            Assert.True((await saleOrderService.RecordLateSaleReceiptAsync(legacySale.Id, buyerId)).IsSuccess);
            Assert.True(legacySale.OrderParties.Single(p => p.Role == PartyRole.Buyer).ReceiptConfirmed);
            Assert.Single(store.StatusHistories, h => h.OrderId == legacySale.Id && (h.Note ?? "").Contains("[Late Acknowledgment]"));
        }

        [Fact]
        public void UnifiedTransactionViews_ContainNoPendingDispatchAfterDeliveryOrCompletion_AndSupportInlineCheckout()
        {
            var dir = new System.IO.DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "SwapIt.PL")))
                dir = dir.Parent;
            Assert.NotNull(dir);

            var plDir = System.IO.Path.Combine(dir!.FullName, "SwapIt.PL");
            var saleTxHtml = System.IO.File.ReadAllText(System.IO.Path.Combine(plDir, "Views", "Orders", "Transaction.cshtml"));
            var checkoutHtml = System.IO.File.ReadAllText(System.IO.Path.Combine(plDir, "Views", "Orders", "Checkout.cshtml"));
            var workspaceHtml = System.IO.File.ReadAllText(System.IO.Path.Combine(plDir, "Views", "Swaps", "Workspace.cshtml"));

            Assert.Contains("saleTransactionRoot", saleTxHtml, StringComparison.Ordinal);
            Assert.Contains("Confirm Receipt", saleTxHtml, StringComparison.Ordinal);
            Assert.Contains("RecordLateReceipt", saleTxHtml, StringComparison.Ordinal);
            Assert.DoesNotContain("Pending dispatch", saleTxHtml, StringComparison.Ordinal);
            Assert.DoesNotContain("Pending dispatch", workspaceHtml, StringComparison.Ordinal);
            Assert.Contains("saleInlineAddressPanel", checkoutHtml, StringComparison.Ordinal);
            Assert.Contains("saleTopUpPanel", checkoutHtml, StringComparison.Ordinal);
        }

        [Fact]
        public async Task OrderLifecycleService_SwapCompletion_RequiresBothReceipts_AndSecondReceiptOrRetryCompletesAndCreditsOnce()
        {
            var store = new InMemoryStore();
            var uow = new TestUnitOfWork(store);
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 10, 40, 0, TimeSpan.Zero));
            var notificationService = new NotificationService(uow, time);
            var auditService = new AuditService(uow, time);
            var walletService = new WalletService(uow, time);
            var lifecycleService = new OrderLifecycleService(uow, new OrderStateMachine(), notificationService, auditService, time);
            var swapOrderService = new SwapOrderService(uow, lifecycleService, notificationService, walletService, time);

            var ownerId = Guid.NewGuid();
            var proposerId = Guid.NewGuid();
            store.Users.AddRange(new[]
            {
                new ApplicationUser { Id = ownerId, FullName = "Owner" },
                new ApplicationUser { Id = proposerId, FullName = "Proposer" }
            });
            store.Wallets.AddRange(new[]
            {
                new Wallet { Id = Guid.NewGuid(), UserId = ownerId, Balance = 100m },
                new Wallet { Id = Guid.NewGuid(), UserId = proposerId, Balance = 100m }
            });

            var listing1 = new Listing { Id = Guid.NewGuid(), OwnerId = ownerId, Status = ListingStatus.Reserved, Title = "Laptop" };
            var listing2 = new Listing { Id = Guid.NewGuid(), OwnerId = proposerId, Status = ListingStatus.Reserved, Title = "Camera" };
            store.Listings.AddRange(new[] { listing1, listing2 });

            var swapOrder = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-LIFECYCLE-SWAP",
                Type = OrderType.Swap,
                Status = OrderStatus.Delivered,
                PaymentMethod = PaymentMethod.Wallet,
                PaymentStatus = PaymentStatus.Paid,
                CashTopUp = 350m,
                PriceDifferenceDirection = PriceDifferenceDirection.OwnerPays,
                OrderItems = new List<OrderItem>
                {
                    new() { Id = Guid.NewGuid(), ListingId = listing1.Id, Listing = listing1, FromUserId = ownerId, ToUserId = proposerId, TitleSnapshot = "Laptop" },
                    new() { Id = Guid.NewGuid(), ListingId = listing2.Id, Listing = listing2, FromUserId = proposerId, ToUserId = ownerId, TitleSnapshot = "Camera" }
                },
                OrderParties = new List<OrderParty>
                {
                    new() { Id = Guid.NewGuid(), UserId = ownerId, Role = PartyRole.Owner, PlatformFee = 30m, AmountToPay = 380m, DetailsConfirmed = true, ReceiptConfirmed = false },
                    new() { Id = Guid.NewGuid(), UserId = proposerId, Role = PartyRole.Proposer, PlatformFee = 30m, AmountToPay = 30m, AmountToReceive = 350m, DetailsConfirmed = true, ReceiptConfirmed = false }
                }
            };
            store.Orders.Add(swapOrder);

            // 1. Direct call with 0 confirmed receipts -> MUST FAIL, stay Delivered/Reserved, zero payout
            var directZero = await lifecycleService.TransitionStatusAsync(swapOrder.Id, OrderStatus.Completed, ownerId, "SwapParty");
            Assert.False(directZero.IsSuccess);
            Assert.Equal(ErrorCode.InvalidOperation, directZero.ErrorCode);
            Assert.Equal(OrderStatus.Delivered, swapOrder.Status);
            Assert.Equal(ListingStatus.Reserved, listing1.Status);
            Assert.Equal(ListingStatus.Reserved, listing2.Status);
            Assert.Empty(store.WalletTransactions);
            Assert.Equal(100m, store.Wallets.Single(w => w.UserId == proposerId).Balance);

            // 2. First receipt via SwapOrderService -> still Delivered; direct call with only 1 confirmed receipt STILL FAILS
            Assert.True((await swapOrderService.ConfirmSwapReceiptAsync(swapOrder.Id, ownerId)).IsSuccess);
            Assert.Equal(OrderStatus.Delivered, swapOrder.Status);

            var directOne = await lifecycleService.TransitionStatusAsync(swapOrder.Id, OrderStatus.Completed, proposerId, "SwapParty");
            Assert.False(directOne.IsSuccess);
            Assert.Equal(ErrorCode.InvalidOperation, directOne.ErrorCode);
            Assert.Equal(OrderStatus.Delivered, swapOrder.Status);
            Assert.Equal(ListingStatus.Reserved, listing1.Status);
            Assert.Equal(ListingStatus.Reserved, listing2.Status);
            Assert.Empty(store.WalletTransactions);
            Assert.Equal(100m, store.Wallets.Single(w => w.UserId == proposerId).Balance);

            // 3. Normal second receipt with simulated concurrency conflict on SaveChanges -> retries cleanly, passes check, completes & credits once
            uow.ThrowConcurrencyOnNextSave = true;
            var secondReceipt = await swapOrderService.ConfirmSwapReceiptAsync(swapOrder.Id, proposerId);
            Assert.True(secondReceipt.IsSuccess);
            Assert.Equal(OrderStatus.Completed, swapOrder.Status);
            Assert.Equal(ListingStatus.Swapped, listing1.Status);
            Assert.Equal(ListingStatus.Swapped, listing2.Status);
            Assert.All(swapOrder.OrderParties, p => Assert.True(p.ReceiptConfirmed));
            Assert.Single(store.WalletTransactions, t => t.OrderId == swapOrder.Id && t.Type == WalletTransactionType.SaleProceeds && t.Amount == 350m);
            Assert.Equal(450m, store.Wallets.Single(w => w.UserId == proposerId).Balance);

            // 4. Retrying confirmation again cannot complete twice or credit twice
            var repeatSecond = await swapOrderService.ConfirmSwapReceiptAsync(swapOrder.Id, proposerId);
            Assert.False(repeatSecond.IsSuccess);
            Assert.Single(store.WalletTransactions, t => t.OrderId == swapOrder.Id && t.Type == WalletTransactionType.SaleProceeds);
            Assert.Equal(450m, store.Wallets.Single(w => w.UserId == proposerId).Balance);
        }

        private sealed class FakeFileStorage : IFileStorageService
        {
            public Task<Result<string>> SaveAsync(SwapIt.BLL.DTOs.Common.FileUploadDto file, string subfolder, CancellationToken ct = default)
                => Task.FromResult(Result<string>.Ok($"/uploads/{subfolder}/{Guid.NewGuid()}.jpg"));
            public Result Delete(string? relativeUrl) => Result.Ok();
        }

        private sealed class InMemoryStore
        {
            public List<ApplicationUser> Users { get; set; } = new();
            public List<Category> Categories { get; set; } = new();
            public List<Address> Addresses { get; set; } = new();
            public List<Listing> Listings { get; set; } = new();
            public List<SwapProposal> SwapProposals { get; set; } = new();
            public List<Order> Orders { get; set; } = new();
            public List<Wallet> Wallets { get; set; } = new();
            public List<WalletTransaction> WalletTransactions { get; set; } = new();
            public List<Notification> Notifications { get; set; } = new();
            public List<AuditLog> AuditLogs { get; set; } = new();
            public List<OrderStatusHistory> StatusHistories { get; set; } = new();
            public FeeSettings FeeSettings { get; set; } = new() { Id = 1, SaleCommissionPercent = 10m, ShippingFee = 60m, SwapFeePerParty = 30m };
        }

        private sealed class TestUnitOfWork : IUnitOfWork
        {
            private readonly InMemoryStore _store;
            private readonly List<Action> _rollbackActions = new();
            public bool ThrowConcurrencyOnNextSave { get; set; }
            public bool HasActiveTransaction { get; private set; }

            public IListingRepository Listings { get; }
            public IOrderRepository Orders { get; }
            public ISwapProposalRepository SwapProposals { get; }
            public INotificationRepository Notifications { get; }
            public IAddressRepository Addresses { get; }
            public IReviewRepository Reviews { get; }
            public IAuditLogRepository AuditLogs { get; }
            public ISettingsRepository Settings { get; }
            public IWalletRepository Wallets { get; }

            public IGenericRepository<OrderNote> OrderNotes => throw new NotImplementedException();
            public ISwapOrderRepository SwapOrders { get; }
            public IFavoriteRepository Favorites { get; }
            public ICategoryRepository Categories { get; }
            public IGenericRepository<Report> Reports => throw new NotImplementedException();

            public TestUnitOfWork(InMemoryStore store)
            {
                _store = store;
                Listings = CreateProxy<IListingRepository>(new FakeListingRepo(_store));
                Orders = CreateProxy<IOrderRepository>(new FakeOrderRepo(_store));
                SwapOrders = CreateProxy<ISwapOrderRepository>(new FakeSwapOrderRepo(_store));
                SwapProposals = CreateProxy<ISwapProposalRepository>(new FakeSwapProposalRepo(_store));
                Notifications = CreateProxy<INotificationRepository>(new FakeNotificationRepo(_store));
                Addresses = CreateProxy<IAddressRepository>(new FakeAddressRepo(_store));
                Reviews = CreateProxy<IReviewRepository>(new FakeReviewRepo());
                AuditLogs = CreateProxy<IAuditLogRepository>(new FakeAuditRepo(_store));
                Settings = CreateProxy<ISettingsRepository>(new FakeSettingsRepo(_store));
                Wallets = CreateProxy<IWalletRepository>(new FakeWalletRepo(_store, _rollbackActions));
                Favorites = CreateProxy<IFavoriteRepository>(new FakeFavoriteRepo());
                Categories = CreateProxy<ICategoryRepository>(new FakeCategoryRepo(_store));
            }

            public IGenericRepository<T> Repository<T>() where T : class
            {
                if (typeof(T) == typeof(ApplicationUser))
                    return (IGenericRepository<T>)CreateProxy<IGenericRepository<ApplicationUser>>(new FakeGenericRepo<ApplicationUser>(_store.Users, u => u.Id));
                if (typeof(T) == typeof(OrderStatusHistory))
                    return (IGenericRepository<T>)CreateProxy<IGenericRepository<OrderStatusHistory>>(new FakeGenericRepo<OrderStatusHistory>(_store.StatusHistories, h => h.Id));
                throw new NotImplementedException(typeof(T).Name);
            }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            {
                if (ThrowConcurrencyOnNextSave)
                {
                    ThrowConcurrencyOnNextSave = false;
                    throw new DbUpdateConcurrencyException("Simulated concurrency conflict.");
                }
                return Task.FromResult(1);
            }

            public int SaveChanges() => 1;

            public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
            {
                HasActiveTransaction = true;
                _rollbackActions.Clear();

                var walletSnapshots = _store.Wallets.Select(w => (w, w.Balance, w.UpdatedAt)).ToList();
                var listingSnapshots = _store.Listings.Select(l => (l, l.Status)).ToList();
                var orderSnapshots = _store.Orders.Select(o => (o, o.Status, o.PaymentStatus, o.PaymentMethod)).ToList();
                var partySnapshots = _store.Orders.SelectMany(o => o.OrderParties).Select(p => (p, p.DetailsConfirmed, p.ReceiptConfirmed)).ToList();
                var orderCount = _store.Orders.Count;
                var txCount = _store.WalletTransactions.Count;
                var propSnapshots = _store.SwapProposals.Select(p => (p, p.Status, p.RespondedAt)).ToList();

                _rollbackActions.Add(() =>
                {
                    foreach (var (w, bal, upd) in walletSnapshots) { w.Balance = bal; w.UpdatedAt = upd; }
                    foreach (var (l, st) in listingSnapshots) { l.Status = st; }
                    foreach (var (o, st, pst, pm) in orderSnapshots) { o.Status = st; o.PaymentStatus = pst; o.PaymentMethod = pm; }
                    foreach (var (p, dc, rc) in partySnapshots) { p.DetailsConfirmed = dc; p.ReceiptConfirmed = rc; }
                    if (_store.Orders.Count > orderCount) _store.Orders.RemoveRange(orderCount, _store.Orders.Count - orderCount);
                    if (_store.WalletTransactions.Count > txCount) _store.WalletTransactions.RemoveRange(txCount, _store.WalletTransactions.Count - txCount);
                    foreach (var (p, st, resp) in propSnapshots) { p.Status = st; p.RespondedAt = resp; }
                });
                return Task.CompletedTask;
            }

            public Task CommitAsync(CancellationToken cancellationToken = default)
            {
                HasActiveTransaction = false;
                _rollbackActions.Clear();
                return Task.CompletedTask;
            }

            public Task RollbackAsync(CancellationToken cancellationToken = default)
            {
                HasActiveTransaction = false;
                foreach (var act in _rollbackActions.AsEnumerable().Reverse()) act();
                _rollbackActions.Clear();
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
            public void Dispose() { }

            private static TInterface CreateProxy<TInterface>(object target) where TInterface : class
            {
                var proxy = DispatchProxy.Create<TInterface, FallbackProxy>();
                ((FallbackProxy)(object)proxy).Target = target;
                return proxy;
            }

            public class FallbackProxy : DispatchProxy
            {
                public object Target { get; set; } = null!;
                protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
                {
                    if (targetMethod == null) return null;
                    var impl = Target.GetType().GetMethod(targetMethod.Name, targetMethod.GetParameters().Select(p => p.ParameterType).ToArray());
                    if (impl != null) return impl.Invoke(Target, args);
                    throw new NotImplementedException($"{Target.GetType().Name}.{targetMethod.Name}");
                }
            }

            private sealed class FakeGenericRepo<T> where T : class
            {
                private readonly List<T> _data;
                private readonly Func<T, Guid> _idSelector;
                public FakeGenericRepo(List<T> data, Func<T, Guid> idSelector) { _data = data; _idSelector = idSelector; }
                public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_data.FirstOrDefault(x => _idSelector(x) == id));
                public Task AddAsync(T entity, CancellationToken ct = default) { _data.Add(entity); return Task.CompletedTask; }
            }

            private sealed class FakeListingRepo
            {
                private readonly InMemoryStore _store;
                public FakeListingRepo(InMemoryStore store) => _store = store;
                public IQueryable<Listing> Query(bool track = false) => _store.Listings.Where(l => !l.IsDeleted).AsTestAsyncQueryable();
                public Task AddAsync(Listing entity, CancellationToken ct = default) { _store.Listings.Add(entity); return Task.CompletedTask; }
                public Task<Listing?> GetDetailsAsync(Guid id, CancellationToken ct = default)
                {
                    var item = _store.Listings.FirstOrDefault(l => l.Id == id && !l.IsDeleted);
                    if (item != null)
                    {
                        item.Owner ??= _store.Users.FirstOrDefault(u => u.Id == item.OwnerId);
                        item.Category ??= _store.Categories.FirstOrDefault(c => c.Id == item.CategoryId);
                    }
                    return Task.FromResult(item);
                }
                public Task<Listing?> GetUserListingAsync(Guid id, Guid ownerId, bool track = false, CancellationToken ct = default)
                    => Task.FromResult(_store.Listings.FirstOrDefault(l => l.Id == id && l.OwnerId == ownerId && !l.IsDeleted));
                public Task<IReadOnlyList<Listing>> GetSimilarListingsAsync(Guid listingId, Guid categoryId, int max = 4, CancellationToken ct = default)
                    => Task.FromResult<IReadOnlyList<Listing>>(Array.Empty<Listing>());
                public Task<IReadOnlyList<Listing>> GetMyListingsAsync(Guid ownerId, string? status = null, CancellationToken ct = default)
                    => Task.FromResult<IReadOnlyList<Listing>>(_store.Listings.Where(l => l.OwnerId == ownerId && !l.IsDeleted).ToList());
                public Task<(IReadOnlyList<Listing> Items, int TotalCount)> SearchActivePagedAsync(
                    string? query, ListingType? listingType, Guid? categoryId, string? governorate,
                    ItemCondition? condition, decimal? minPrice, decimal? maxPrice, string? sortBy,
                    int page, int pageSize, Guid? excludeOwnerId = null, CancellationToken ct = default)
                {
                    var q = _store.Listings.Where(l => !l.IsDeleted && l.Status == ListingStatus.Active);
                    if (excludeOwnerId.HasValue && excludeOwnerId.Value != Guid.Empty)
                        q = q.Where(l => l.OwnerId != excludeOwnerId.Value);
                    if (listingType.HasValue)
                        q = q.Where(l => l.ListingType == listingType.Value || l.ListingType == ListingType.Both);
                    q = sortBy switch
                    {
                        "price_asc" => q.OrderBy(l => l.Price),
                        "price_desc" => q.OrderByDescending(l => l.Price),
                        _ => q.OrderByDescending(l => l.CreatedAt)
                    };
                    var total = q.Count();
                    var items = q.Skip((Math.Max(1, page) - 1) * pageSize).Take(pageSize).ToList();
                    return Task.FromResult<(IReadOnlyList<Listing>, int)>((items, total));
                }
            }

            private sealed class FakeOrderRepo
            {
                private readonly InMemoryStore _store;
                public FakeOrderRepo(InMemoryStore store) => _store = store;
                public IQueryable<Order> Query(bool track = false)
                {
                    foreach (var o in _store.Orders)
                    {
                        foreach (var item in o.OrderItems)
                        {
                            item.Listing ??= _store.Listings.FirstOrDefault(l => l.Id == item.ListingId);
                        }
                        foreach (var party in o.OrderParties)
                        {
                            party.User ??= _store.Users.FirstOrDefault(u => u.Id == party.UserId);
                        }
                    }
                    return _store.Orders.AsTestAsyncQueryable();
                }
                public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default)
                    => Task.FromResult(_store.Orders.FirstOrDefault(o => o.Id == id));
                public Task<Order?> GetOrderDetailsAdminAsync(Guid orderId, CancellationToken ct = default)
                    => Task.FromResult(Query(false).FirstOrDefault(o => o.Id == orderId));
                public Task AddAsync(Order entity, CancellationToken ct = default) { _store.Orders.Add(entity); return Task.CompletedTask; }
                public Task<bool> HasActiveOrderForListingAsync(Guid listingId, CancellationToken ct = default)
                    => Task.FromResult(_store.Orders.Any(o => o.OrderItems.Any(i => i.ListingId == listingId && i.IsActive) && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Completed));
                public Task<Order?> GetBuyerOrderDetailsAsync(Guid orderId, Guid buyerId, CancellationToken ct = default)
                    => Task.FromResult(_store.Orders.FirstOrDefault(o => o.Id == orderId && o.OrderParties.Any(p => p.UserId == buyerId && p.Role == PartyRole.Buyer)));
            }

            private sealed class FakeSwapOrderRepo
            {
                private readonly InMemoryStore _store;
                public FakeSwapOrderRepo(InMemoryStore store) => _store = store;
                public IQueryable<Order> Query(bool track = false)
                {
                    foreach (var o in _store.Orders)
                    {
                        foreach (var item in o.OrderItems)
                            item.Listing ??= _store.Listings.FirstOrDefault(l => l.Id == item.ListingId);
                        foreach (var party in o.OrderParties)
                            party.User ??= _store.Users.FirstOrDefault(u => u.Id == party.UserId);
                    }
                    return _store.Orders.AsTestAsyncQueryable();
                }
                public void MarkConfirmationChanged(Order order) { }
                public Task<Order?> GetSwapOrderDetailsAsync(Guid orderId, Guid userId, CancellationToken ct = default)
                {
                    var order = Query(false).FirstOrDefault(o => o.Id == orderId && o.Type == OrderType.Swap && o.OrderParties.Any(p => p.UserId == userId));
                    return Task.FromResult(order);
                }
                public Task<Order?> GetSwapOrderForConfirmationAsync(Guid orderId, Guid userId, bool track = true, CancellationToken ct = default)
                {
                    var order = Query(track).FirstOrDefault(o => o.Id == orderId && o.Type == OrderType.Swap && o.OrderParties.Any(p => p.UserId == userId));
                    return Task.FromResult(order);
                }
            }

            private sealed class FakeSwapProposalRepo
            {
                private readonly InMemoryStore _store;
                public FakeSwapProposalRepo(InMemoryStore store) => _store = store;
                public IQueryable<SwapProposal> Query(bool track = false)
                {
                    foreach (var p in _store.SwapProposals)
                    {
                        p.TargetListing ??= _store.Listings.FirstOrDefault(l => l.Id == p.TargetListingId);
                        p.OfferedListing ??= _store.Listings.FirstOrDefault(l => l.Id == p.OfferedListingId);
                        p.Proposer ??= _store.Users.FirstOrDefault(u => u.Id == p.ProposerId);
                    }
                    return _store.SwapProposals.AsTestAsyncQueryable();
                }
                public Task AddAsync(SwapProposal entity, CancellationToken ct = default) { _store.SwapProposals.Add(entity); return Task.CompletedTask; }
                public Task<bool> HasPendingProposalAsync(Guid targetId, Guid offeredId, CancellationToken ct = default)
                    => Task.FromResult(_store.SwapProposals.Any(p => p.TargetListingId == targetId && p.OfferedListingId == offeredId && p.Status == ProposalStatus.Pending));
            }

            private sealed class FakeWalletRepo
            {
                private readonly InMemoryStore _store;
                private readonly List<Action> _rollbackActions;
                public FakeWalletRepo(InMemoryStore store, List<Action> rollbackActions) { _store = store; _rollbackActions = rollbackActions; }
                public Task<Wallet?> GetByUserIdAsync(Guid userId, bool track = false, CancellationToken ct = default)
                    => Task.FromResult(_store.Wallets.FirstOrDefault(w => w.UserId == userId));
                public Task AddAsync(Wallet entity, CancellationToken ct = default) { _store.Wallets.Add(entity); return Task.CompletedTask; }
                public Task<WalletTransaction?> GetByIdempotencyKeyAsync(Guid walletId, string idempotencyKey, CancellationToken ct = default)
                    => Task.FromResult(_store.WalletTransactions.FirstOrDefault(t => t.WalletId == walletId && t.IdempotencyKey == idempotencyKey));
                public Task<WalletTransaction?> GetSucceededOrderTransactionAsync(Guid walletId, Guid orderId, WalletTransactionType type, CancellationToken ct = default)
                    => Task.FromResult(_store.WalletTransactions.FirstOrDefault(t => t.WalletId == walletId && t.OrderId == orderId && t.Type == type && t.Status == WalletTransactionStatus.Succeeded));
                public Task<IReadOnlyList<WalletTransaction>> GetTransactionsByWalletIdAsync(Guid walletId, int max = 100, CancellationToken ct = default)
                    => Task.FromResult<IReadOnlyList<WalletTransaction>>(_store.WalletTransactions.Where(t => t.WalletId == walletId).OrderByDescending(t => t.CreatedAt).Take(max).ToList());
                public Task AddTransactionAsync(WalletTransaction tx, CancellationToken ct = default) { _store.WalletTransactions.Add(tx); return Task.CompletedTask; }
                public Task<IReadOnlyList<WalletTransaction>> GetSucceededTransactionsByOrderIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default)
                    => Task.FromResult<IReadOnlyList<WalletTransaction>>(_store.WalletTransactions.Where(t => t.OrderId.HasValue && orderIds.Contains(t.OrderId.Value) && t.Status == WalletTransactionStatus.Succeeded).ToList());
            }

            private sealed class FakeAddressRepo
            {
                private readonly InMemoryStore _store;
                public FakeAddressRepo(InMemoryStore store) => _store = store;
                public Task<IReadOnlyList<Address>> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
                    => Task.FromResult<IReadOnlyList<Address>>(_store.Addresses.Where(a => a.UserId == userId).ToList());
                public Task<Address?> GetByIdAsync(Guid id, CancellationToken ct = default)
                    => Task.FromResult(_store.Addresses.FirstOrDefault(a => a.Id == id));
            }

            private sealed class FakeNotificationRepo
            {
                private readonly InMemoryStore _store;
                public FakeNotificationRepo(InMemoryStore store) => _store = store;
                public void Add(Notification entity) => _store.Notifications.Add(entity);
            }

            private sealed class FakeAuditRepo
            {
                private readonly InMemoryStore _store;
                public FakeAuditRepo(InMemoryStore store) => _store = store;
                public Task AddAsync(AuditLog entity, CancellationToken ct = default) { _store.AuditLogs.Add(entity); return Task.CompletedTask; }
            }

            private sealed class FakeReviewRepo
            {
                public Task<(decimal AverageRating, int Count)> GetUserRatingStatsAsync(Guid reviewedUserId, CancellationToken ct = default) => Task.FromResult((0m, 0));
                public Task<bool> HasUserReviewedOrderAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default) => Task.FromResult(false);
            }

            private sealed class FakeSettingsRepo
            {
                private readonly InMemoryStore _store;
                public FakeSettingsRepo(InMemoryStore store) => _store = store;
                public Task<FeeSettings> GetFeeSettingsAsync(CancellationToken ct = default) => Task.FromResult(_store.FeeSettings);
            }

            private sealed class FakeCategoryRepo
            {
                private readonly InMemoryStore _store;
                public FakeCategoryRepo(InMemoryStore store) => _store = store;
                public Task<Category?> GetByIdAsync(Guid id, CancellationToken ct = default)
                    => Task.FromResult(_store.Categories.FirstOrDefault(c => c.Id == id));
                public IQueryable<Category> Query(bool track = false) => _store.Categories.AsTestAsyncQueryable();
            }

            private sealed class FakeFavoriteRepo
            {
                public Task<bool> IsFavoriteAsync(Guid userId, Guid listingId, CancellationToken ct = default) => Task.FromResult(false);
            }
        }
    }
}
