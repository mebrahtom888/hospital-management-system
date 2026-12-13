using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Account administration. Rules (approved matrix):
/// only Admins may create/edit/reset accounts; accounts are DISABLED, never
/// deleted; you can never change your own role/status; there must always be
/// at least one active administrator; every account can change its OWN
/// password.
/// </summary>
public interface IUserService
{
    /// <summary>All accounts for the grid, ordered by username.</summary>
    Task<IReadOnlyList<UserListItem>> GetAllAsync();

    /// <summary>Search by username, full name or role.</summary>
    Task<IReadOnlyList<UserListItem>> SearchAsync(string? term);

    /// <summary>Creates an account (username + profile + password).</summary>
    Task<ServiceResult<User>> CreateAsync(User user, string password, string confirmPassword);

    /// <summary>Updates full name, role and active flag of an existing account.</summary>
    Task<ServiceResult> UpdateAsync(User user);

    /// <summary>Admin sets a new password for another account.</summary>
    Task<ServiceResult> ResetPasswordAsync(int userId, string newPassword, string confirmPassword);

    /// <summary>Any signed-in user changes their own password.</summary>
    Task<ServiceResult> ChangeOwnPasswordAsync(string currentPassword, string newPassword, string confirmPassword);
}
