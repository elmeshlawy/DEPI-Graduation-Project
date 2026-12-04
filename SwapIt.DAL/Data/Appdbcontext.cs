using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.DAL.Data
{
    /// <summary>
    /// Entity Framework Core database context for the SwapIt solution.
    /// Manages database tables, Identity tables, string enum conversions, and decimal precision.
    /// Acts as the session gateway used by the Unit of Work and Repositories.
    /// </summary>
    public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Address> Addresses => Set<Address>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Favorite> Favorites => Set<Favorite>();
        public DbSet<FeeSettings> FeeSettings => Set<FeeSettings>();
        public DbSet<Listing> Listings => Set<Listing>();
        public DbSet<ListingAcceptedCategory> ListingAcceptedCategories => Set<ListingAcceptedCategory>();
        public DbSet<ListingImage> ListingImages => Set<ListingImage>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<OrderNote> OrderNotes => Set<OrderNote>();
        public DbSet<OrderParty> OrderParties => Set<OrderParty>();
        public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
        public DbSet<Report> Reports => Set<Report>();
        public DbSet<Review> Reviews => Set<Review>();
        public DbSet<SwapProposal> SwapProposals => Set<SwapProposal>();
        public DbSet<Wallet> Wallets => Set<Wallet>();
        public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();

        /// <summary>
        /// Configures model conventions across all entities.
        /// Converts enums to readable strings and standardizes money decimal precision to (18, 2).
        /// </summary>
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            base.ConfigureConventions(configurationBuilder);

            // Store all enums as strings: improves SQL readability and protects against enum reordering
            configurationBuilder.Properties<ItemCondition>().HaveConversion<string>();
            configurationBuilder.Properties<ListingStatus>().HaveConversion<string>();
            configurationBuilder.Properties<ListingType>().HaveConversion<string>();
            configurationBuilder.Properties<NotificationType>().HaveConversion<string>();
            configurationBuilder.Properties<OrderStatus>().HaveConversion<string>();
            configurationBuilder.Properties<OrderStatus?>().HaveConversion<string>();
            configurationBuilder.Properties<OrderType>().HaveConversion<string>();
            configurationBuilder.Properties<PartyRole>().HaveConversion<string>();
            configurationBuilder.Properties<PaymentMethod>().HaveConversion<string>();
            configurationBuilder.Properties<PaymentStatus>().HaveConversion<string>();
            configurationBuilder.Properties<PriceDifferenceDirection>().HaveConversion<string>();
            configurationBuilder.Properties<PriceDifferenceDirection?>().HaveConversion<string>();
            configurationBuilder.Properties<ProposalStatus>().HaveConversion<string>();
            configurationBuilder.Properties<ReportStatus>().HaveConversion<string>();
            configurationBuilder.Properties<ReportTargetType>().HaveConversion<string>();
            configurationBuilder.Properties<WalletTransactionType>().HaveConversion<string>();
            configurationBuilder.Properties<WalletTransactionStatus>().HaveConversion<string>();

            // Decimal precision (18,2) for all decimal/money fields: prevents truncation of monetary values
            configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
            configurationBuilder.Properties<decimal?>().HavePrecision(18, 2);
        }

        /// <summary>
        /// Applies Fluent API entity type configurations discovered in this assembly.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
