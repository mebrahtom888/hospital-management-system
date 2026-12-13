using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Repositories;

public class UserRepository : BaseRepository<User>, IUserRepository
{
    public UserRepository(HmsDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<UserListItem>> ListForGridAsync()
        => await Set.AsNoTracking()
                   .OrderBy(u => u.Username)
                   .Select(Project)
                   .ToListAsync();

    public async Task<IReadOnlyList<UserListItem>> SearchAsync(string term)
        => await Set.AsNoTracking()
                   .Where(u => u.Username.Contains(term)
                               || u.FullName.Contains(term)
                               || u.Role.Contains(term))
                   .OrderBy(u => u.Username)
                   .Select(Project)
                   .ToListAsync();

    public async Task<bool> UsernameExistsAsync(string username, int excludeUserId = 0)
    {
        var name = username.Trim().ToLower();
        return await Set.AnyAsync(u =>
            u.Username.ToLower() == name && u.UserId != excludeUserId);
    }

    public async Task<int> CountActiveAdminsAsync()
        => await Set.CountAsync(u => u.IsActive && u.Role == User.RoleAdmin);

    public Task<User?> FindByUsernameAsync(string username)
    {
        var name = username.Trim();
        return Set.FirstOrDefaultAsync(u => u.Username == name);
    }

    /// <summary>
    /// Ordering happens BEFORE the projection (EF Core rule). PasswordHash
    /// is intentionally absent from the DTO.
    /// </summary>
    private static readonly System.Linq.Expressions.Expression<Func<User, UserListItem>> Project =
        u => new UserListItem(
            u.UserId,
            u.Username,
            u.FullName,
            u.Role,
            u.IsActive,
            u.CreatedAt);
}
