using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.DAL.Repositories.Interfaces
{
    /// <summary>
    /// Base generic repository contract providing standard CRUD and query operations across domain entities.
    /// Encapsulates Entity Framework Core operations to keep services decoupled from EF specifics.
    /// </summary>
    /// <typeparam name="T">Entity class type mapped in DbContext.</typeparam>
    public interface IGenericRepository<T> where T : class
    {
        /// <summary>Finds an entity by primary key (Guid) asynchronously.</summary>
        Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
        /// <summary>Retrieves all entities untracked as a read-only list.</summary>
        Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
        /// <summary>Retrieves all entities matching a predicate untracked.</summary>
        Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
        /// <summary>Checks whether any entity satisfies the given condition.</summary>
        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
        /// <summary>Counts entities satisfying an optional condition.</summary>
        Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);
        /// <summary>Returns an IQueryable with optional change tracking for custom composable queries.</summary>
        IQueryable<T> Query(bool track = false);

        /// <summary>Stages a new entity for insertion on next SaveChanges.</summary>
        Task AddAsync(T entity, CancellationToken ct = default);
        /// <summary>Marks an existing entity as modified.</summary>
        void Update(T entity);
        /// <summary>Stages an entity for deletion on next SaveChanges.</summary>
        void Remove(T entity);

        // Synchronous compatibility methods
        T? GetById(Guid id);
        IEnumerable<T> GetAll();
        IEnumerable<T> Find(Expression<Func<T, bool>> predicate);
        bool Any(Expression<Func<T, bool>> predicate);
        int Count(Expression<Func<T, bool>>? predicate = null);
        void Add(T entity);
    }
}
