using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Repositories;

public interface IUserRepository : IRepository<User>
{
    /// <summary>All accounts for the grid, ordered by username.</summary>
    Task<IReadOnlyList<UserListItem>> ListForGridAsync();

    /// <summary>Search by username, full name or role.</summary>
    Task<IReadOnlyList<UserListItem>> SearchAsync(string term);

    /// <summary>Case-insensitive username check (optionally excluding one id).</summary>
    Task<bool> UsernameExistsAsync(string username, int excludeUserId = 0);

    /// <summary>Active Admin accounts - protects against locking out admin access.</summary>
    Task<int> CountActiveAdminsAsync();

    /// <summary>Tracked entity by username, used for password verification.</summary>
    Task<User?> FindByUsernameAsync(string username);
}
