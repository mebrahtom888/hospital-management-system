namespace HospitalManagementSystem.Models;

/// <summary>
/// System user account used for authentication and role-based access.
/// </summary>
public class User
{
    public const string RoleAdmin = "Admin";
    public const string RoleStaff = "Staff";

    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = RoleStaff;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsAdmin => Role == RoleAdmin;
}
