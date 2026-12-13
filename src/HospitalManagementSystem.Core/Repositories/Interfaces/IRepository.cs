namespace HospitalManagementSystem.Repositories;

/// <summary>
/// Generic CRUD contract implemented by <see cref="BaseRepository{TEntity}"/>.
/// Keeps the data-access shape identical for every entity.
/// </summary>
public interface IRepository<TEntity> where TEntity : class
{
    /// <summary>All records without change tracking - safe for grids.</summary>
    Task<IReadOnlyList<TEntity>> ListAsync();

    /// <summary>A change-tracked record by primary key, or null when missing.</summary>
    Task<TEntity?> FindAsync(int id);

    Task AddAsync(TEntity entity);

    void Remove(TEntity entity);

    Task SaveChangesAsync();
}
