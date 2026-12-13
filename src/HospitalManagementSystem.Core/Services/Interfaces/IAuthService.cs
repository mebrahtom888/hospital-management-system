using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Authenticates system users and reports why a login attempt failed.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Validates the username/password combination.
    /// On success the authenticated <see cref="User"/> is returned.
    /// </summary>
    Task<ServiceResult<User>> LoginAsync(string username, string password);
}
