using Microsoft.EntityFrameworkCore.Storage;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _context;
        private readonly ConcurrentDictionary<Type, object> _repos = new();
        private IDbContextTransaction? _transaction;

        private IListingRepository? _listings;
        private IOrderRepository? _orders;
        private IGenericRepository<OrderNote>? _orderNotes;
        private ISwapOrderRepository? _swapOrders;
        private ISwapProposalRepository? _swapProposals;
        private INotificationRepository? _notifications;
        private IAddressRepository? _addresses;
        private IFavoriteRepository? _favorites;
        private IReviewRepository? _reviews;
        private IAuditLogRepository? _auditLogs;
        private ISettingsRepository? _settings;
        private ICategoryRepository? _categories;
        private IGenericRepository<Report>? _reports;

        public UnitOfWork(AppDbContext context)
        {
            _context = context;
        }

        public IListingRepository Listings => _listings ??= new ListingRepository(_context);
        public IOrderRepository Orders => _orders ??= new OrderRepository(_context);
        public IGenericRepository<OrderNote> OrderNotes => _orderNotes ??= new GenericRepository<OrderNote>(_context);
        public ISwapOrderRepository SwapOrders => _swapOrders ??= new SwapOrderRepository(_context);
        public ISwapProposalRepository SwapProposals => _swapProposals ??= new SwapProposalRepository(_context);
        public INotificationRepository Notifications => _notifications ??= new NotificationRepository(_context);
        public IAddressRepository Addresses => _addresses ??= new AddressRepository(_context);
        public IFavoriteRepository Favorites => _favorites ??= new FavoriteRepository(_context);
        public IReviewRepository Reviews => _reviews ??= new ReviewRepository(_context);
        public IAuditLogRepository AuditLogs => _auditLogs ??= new AuditLogRepository(_context);
        public ISettingsRepository Settings => _settings ??= new SettingsRepository(_context);
        public ICategoryRepository Categories => _categories ??= new CategoryRepository(_context);
        public IGenericRepository<Report> Reports => _reports ??= new GenericRepository<Report>(_context);

        public IGenericRepository<T> Repository<T>() where T : class
        {
            return (IGenericRepository<T>)_repos.GetOrAdd(typeof(T), _ => new GenericRepository<T>(_context));
        }

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }

        public int SaveChanges()
        {
            return _context.SaveChanges();
        }

        public bool HasActiveTransaction => _transaction != null || _context.Database.CurrentTransaction != null;

        public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_transaction != null)
                return;

            _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        public async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                if (_transaction != null)
                {
                    await _transaction.CommitAsync(cancellationToken);
                }
            }
            finally
            {
                if (_transaction != null)
                {
                    await _transaction.DisposeAsync();
                    _transaction = null;
                }
            }
        }

        public async Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (_transaction != null)
                {
                    await _transaction.RollbackAsync(cancellationToken);
                }
            }
            finally
            {
                if (_transaction != null)
                {
                    await _transaction.DisposeAsync();
                    _transaction = null;
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_transaction != null)
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
            await _context.DisposeAsync();
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _transaction = null;
            _context.Dispose();
        }
    }
}
