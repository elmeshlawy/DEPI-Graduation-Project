using SwapIt.DAL.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Coordinates operations across multiple repositories and manages transactional boundaries (BR-04, BR-07).
    /// Guarantees that changes to multiple entities (listings, orders, items, histories) commit atomically or roll back.
    /// Sits between BLL services and DAL repositories (Service -> UnitOfWork -> Repository -> AppDbContext).
    /// </summary>
    public interface IUnitOfWork : IAsyncDisposable, IDisposable
    {
        IListingRepository Listings { get; }
        IOrderRepository Orders { get; }
        IGenericRepository<OrderNote> OrderNotes { get; }
        ISwapOrderRepository SwapOrders { get; }
        ISwapProposalRepository SwapProposals { get; }
        INotificationRepository Notifications { get; }
        IAddressRepository Addresses { get; }
        IFavoriteRepository Favorites { get; }
        IReviewRepository Reviews { get; }
        IAuditLogRepository AuditLogs { get; }
        ISettingsRepository Settings { get; }
        ICategoryRepository Categories { get; }
        IGenericRepository<Report> Reports { get; }
        IWalletRepository Wallets { get; }

        /// <summary>Resolves or instantiates a generic repository for the specified entity type.</summary>
        IGenericRepository<T> Repository<T>() where T : class;

        /// <summary>Persists all staged entity changes across repositories to the underlying database.</summary>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        /// <summary>Synchronous persistence helper for legacy callers.</summary>
        int SaveChanges();

        /// <summary>Indicates whether an explicit database transaction is currently open on this context.</summary>
        bool HasActiveTransaction { get; }
        /// <summary>Begins an explicit database transaction to wrap multi-step operations atomically (BR-04, BR-07).</summary>
        Task BeginTransactionAsync(CancellationToken cancellationToken = default);
        /// <summary>Saves all pending changes and commits the active database transaction.</summary>
        Task CommitAsync(CancellationToken cancellationToken = default);
        /// <summary>Rolls back all uncommitted changes within the active transaction in the event of an error.</summary>
        Task RollbackAsync(CancellationToken cancellationToken = default);

        /// <summary>Clears tracked entities in the underlying DbContext so concurrency retries can reload clean state.</summary>
        void ClearChangeTracker() { }
    }
}
