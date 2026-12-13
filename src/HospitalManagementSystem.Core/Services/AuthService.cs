using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Authenticates users against the Users table using PBKDF2 password hashing.
/// </summary>
public class AuthService : IAuthService
{
    private readonly HmsDbContext _db;

    public AuthService(HmsDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<User>> LoginAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return ServiceResult<User>.Fail("Please enter both username and password.");
        }

        var name = username.Trim();
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == name);

        // Unknown user and wrong password return the same message so that
        // the login form cannot be used to discover valid usernames.
        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            return ServiceResult<User>.Fail("Invalid username or password.");
        }

        if (!user.IsActive)
        {
            return ServiceResult<User>.Fail("This account is disabled. Contact the administrator.");
        }

        return ServiceResult<User>.Ok(user);
    }
}
