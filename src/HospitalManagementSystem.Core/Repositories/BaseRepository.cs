using HospitalManagementSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Repositories;

/// <summary>
/// Base repository: shares the DbContext and implements the common async
/// operations. Entity-specific queries are added by concrete repositories.
/// </summary>
public abstract class BaseRepository<TEntity> : IRepository<TEntity> where TEntity : class
{
    protected readonly HmsDbContext Context;
    protected readonly DbSet<TEntity> Set;

    protected BaseRepository(HmsDbContext context)
    {
        Context = context;
        Set = context.Set<TEntity>();
    }

    public virtual async Task<IReadOnlyList<TEntity>> ListAsync()
        => await Set.AsNoTracking().ToListAsync();

    public virtual async Task<TEntity?> FindAsync(int id)
        => await Set.FindAsync(id);

    public virtual async Task AddAsync(TEntity entity)
        => await Set.AddAsync(entity);

    public virtual void Remove(TEntity entity)
        => Set.Remove(entity);

    public virtual async Task SaveChangesAsync()
        => await Context.SaveChangesAsync();
}
