using SwapIt.DAL.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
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

        IGenericRepository<T> Repository<T>() where T : class;

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        int SaveChanges();

        bool HasActiveTransaction { get; }
        Task BeginTransactionAsync(CancellationToken cancellationToken = default);
        Task CommitAsync(CancellationToken cancellationToken = default);
        Task RollbackAsync(CancellationToken cancellationToken = default);
    }
}
