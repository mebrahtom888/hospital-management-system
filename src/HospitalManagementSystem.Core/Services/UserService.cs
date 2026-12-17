using System.Data.Common;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _users;

    public UserService(IUserRepository users)
    {
        _users = users;
    }

    public Task<IReadOnlyList<UserListItem>> GetAllAsync()
        => _users.ListForGridAsync();

    public async Task<IReadOnlyList<UserListItem>> SearchAsync(string? term)
    {
        return string.IsNullOrWhiteSpace(term)
            ? await _users.ListForGridAsync()
            : await _users.SearchAsync(term.Trim());
    }

    public async Task<ServiceResult<User>> CreateAsync(User user, string password, string confirmPassword)
    {
        if (!Permissions.CanManageUsers)
        {
            return ServiceResult<User>.Fail(Permissions.AdminOnly("manage user accounts"));
        }

        var profileError = ValidateProfile(user.Username, user.FullName, user.Role);
        if (profileError is not null)
        {
            return ServiceResult<User>.Fail(profileError);
        }

        var passwordError = ValidatePassword(password, confirmPassword);
        if (passwordError is not null)
        {
            return ServiceResult<User>.Fail(passwordError);
        }

        user.Username = user.Username.Trim();
        user.FullName = user.FullName.Trim();

        try
        {
            if (await _users.UsernameExistsAsync(user.Username))
            {
                return ServiceResult<User>.Fail(
                    $"The username '{user.Username}' is already taken.");
            }

            user.PasswordHash = PasswordHasher.Hash(password);
            user.CreatedAt = DateTime.UtcNow;
            await _users.AddAsync(user);
            await _users.SaveChangesAsync();
            AppLogger.Audit("User.Create", $"userId={user.UserId} username='{user.Username}' role='{user.Role}'");
            return ServiceResult<User>.Ok(user);
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult<User>.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult<User>.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> UpdateAsync(User user)
    {
        if (!Permissions.CanManageUsers)
        {
            return ServiceResult.Fail(Permissions.AdminOnly("manage user accounts"));
        }

        var profileError = ValidateProfile(
            username: string.Empty, user.FullName, user.Role, usernameRequired: false);
        if (profileError is not null)
        {
            return ServiceResult.Fail(profileError);
        }

        try
        {
            var existing = await _users.FindAsync(user.UserId);
            if (existing is null)
            {
                return ServiceResult.Fail(
                    "This account no longer exists - it may have been removed by another administrator.");
            }

            var roleChanged = user.Role != existing.Role;
            var statusChanged = user.IsActive != existing.IsActive;
            var isSelf = SessionManager.CurrentUser?.UserId == existing.UserId;

            // Self-lockout guard: nobody may demote or disable themselves -
            // the session would keep running but the next login would be gone.
            if (isSelf && (roleChanged || statusChanged))
            {
                return ServiceResult.Fail(
                    "You cannot change your own role or status. " +
                    "Ask another administrator to do it.");
            }

            // Last-admin guard: disabling or demoting the final active admin
            // would leave the system without an administrator.
            if (existing.IsActive && existing.IsAdmin && (roleChanged || statusChanged))
            {
                var activeAdmins = await _users.CountActiveAdminsAsync();
                if (activeAdmins <= 1)
                {
                    return ServiceResult.Fail(
                        "There must always be at least one active administrator. " +
                        "Promote another account to Admin first.");
                }
            }

            existing.FullName = user.FullName.Trim();
            existing.Role = user.Role;
            existing.IsActive = user.IsActive;

            await _users.SaveChangesAsync();
            AppLogger.Audit("User.Update",
                $"userId={existing.UserId} username='{existing.Username}' role='{existing.Role}' active={existing.IsActive}");
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> ResetPasswordAsync(int userId, string newPassword, string confirmPassword)
    {
        if (!Permissions.CanManageUsers)
        {
            return ServiceResult.Fail(Permissions.AdminOnly("reset passwords"));
        }

        var passwordError = ValidatePassword(newPassword, confirmPassword);
        if (passwordError is not null)
        {
            return ServiceResult.Fail(passwordError);
        }

        try
        {
            var existing = await _users.FindAsync(userId);
            if (existing is null)
            {
                return ServiceResult.Fail("This account no longer exists.");
            }

            existing.PasswordHash = PasswordHasher.Hash(newPassword);
            await _users.SaveChangesAsync();
            AppLogger.Audit("User.ResetPassword", $"userId={existing.UserId} username='{existing.Username}'");
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> ChangeOwnPasswordAsync(
        string currentPassword, string newPassword, string confirmPassword)
    {
        var sessionUser = SessionManager.CurrentUser;
        if (sessionUser is null)
        {
            return ServiceResult.Fail("No active session - please log in again.");
        }

        var passwordError = ValidatePassword(newPassword, confirmPassword);
        if (passwordError is not null)
        {
            return ServiceResult.Fail(passwordError);
        }

        if (string.Equals(currentPassword, newPassword, StringComparison.Ordinal))
        {
            return ServiceResult.Fail("The new password must differ from the current one.");
        }

        try
        {
            var existing = await _users.FindAsync(sessionUser.UserId);
            if (existing is null)
            {
                return ServiceResult.Fail("Your account no longer exists.");
            }

            if (!PasswordHasher.Verify(currentPassword, existing.PasswordHash))
            {
                return ServiceResult.Fail("The current password is incorrect.");
            }

            existing.PasswordHash = PasswordHasher.Hash(newPassword);
            await _users.SaveChangesAsync();
            AppLogger.Audit("User.ChangeOwnPassword", $"userId={existing.UserId} username='{existing.Username}'");
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Connection(ex));
        }
    }

    // ------------------------------------------------------------------ rules

    private static string? ValidateProfile(
        string username, string fullName, string role, bool usernameRequired = true)
    {
        if (usernameRequired)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return "Username is required.";
            }

            if (username.Trim().Length is < 3 or > 50)
            {
                return "Username must be between 3 and 50 characters.";
            }

            if (!username.Trim().All(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-'))
            {
                return "Username may only contain letters, digits, dots, underscores or dashes.";
            }
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            return "Full name is required.";
        }

        if (fullName.Trim().Length > 100)
        {
            return "Full name cannot exceed 100 characters.";
        }

        if (role is not (User.RoleAdmin or User.RoleStaff))
        {
            return "Role must be Admin or Staff.";
        }

        return null;
    }

    /// <summary>Password policy shared by create, reset and change.</summary>
    private static string? ValidatePassword(string password, string confirmPassword)
    {
        if (string.IsNullOrEmpty(password))
        {
            return "Password is required.";
        }

        if (password.Length < 8 || password.Length > 100)
        {
            return "Password must be between 8 and 100 characters.";
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            return "Password must contain at least one letter and one digit.";
        }

        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            return "The password confirmation does not match.";
        }

        return null;
    }
}
