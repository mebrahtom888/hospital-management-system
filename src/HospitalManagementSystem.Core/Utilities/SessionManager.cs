using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Utilities;

/// <summary>
/// Holds the currently signed-in user for the lifetime of the session.
/// </summary>
public static class SessionManager
{
    private static User? _currentUser;

    public static User? CurrentUser => _currentUser;

    public static bool IsLoggedIn => _currentUser is not null;

    public static bool IsAdmin => _currentUser?.IsAdmin == true;

    public static string DisplayName =>
        _currentUser is null ? string.Empty : $"{_currentUser.FullName} ({_currentUser.Role})";

    public static void Start(User user)
    {
        _currentUser = user ?? throw new ArgumentNullException(nameof(user));
    }

    public static void Clear() => _currentUser = null;
}
