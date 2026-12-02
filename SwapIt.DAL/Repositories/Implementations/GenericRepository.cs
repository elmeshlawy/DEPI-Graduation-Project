using Microsoft.EntityFrameworkCore;
using SwapIt.DAL.Data;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Implementations
{
    /// <summary>
    /// Generic EF Core repository implementation.
    /// Uses AsNoTracking by default for high-performance read queries, and tracks entities for updates.
    /// Sits at the DAL foundation: AppDbContext -> GenericRepository -> UnitOfWork.
    /// </summary>
    /// <typeparam name="T">Database entity type.</typeparam>
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly AppDbContext _context;
        protected readonly DbSet<T> _set;

        public GenericRepository(AppDbContext context)
        {
            _context = context;
            _set = context.Set<T>();
        }

        public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            await _set.FirstOrDefaultAsync(e => EF.Property<Guid>(e, "Id") == id, ct);

        // Untracked read query minimizes memory overhead and garbage collection pressure
        public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default) =>
            await _set.AsNoTracking().ToListAsync(ct);

        public virtual async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) =>
            await _set.AsNoTracking().Where(predicate).ToListAsync(ct);

        public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) =>
            await _set.AnyAsync(predicate, ct);

        public virtual async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default) =>
            predicate is null ? await _set.CountAsync(ct) : await _set.CountAsync(predicate, ct);

        public virtual IQueryable<T> Query(bool track = false) =>
            track ? _set : _set.AsNoTracking();

        public virtual async Task AddAsync(T entity, CancellationToken ct = default) =>
            await _set.AddAsync(entity, ct);

        public virtual void Update(T entity) => _set.Update(entity);

        public virtual void Remove(T entity) => _set.Remove(entity);

        // Sync legacy methods
        public virtual T? GetById(Guid id) =>
            _set.FirstOrDefault(e => EF.Property<Guid>(e, "Id") == id);

        public virtual IEnumerable<T> GetAll() =>
            _set.AsNoTracking().ToList();

        public virtual IEnumerable<T> Find(Expression<Func<T, bool>> predicate) =>
            _set.AsNoTracking().Where(predicate).ToList();

        public virtual bool Any(Expression<Func<T, bool>> predicate) =>
            _set.Any(predicate);

        public virtual int Count(Expression<Func<T, bool>>? predicate = null) =>
            predicate is null ? _set.Count() : _set.Count(predicate);

        public virtual void Add(T entity) => _set.Add(entity);
    }
}
