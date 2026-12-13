namespace HospitalManagementSystem.Services;

/// <summary>
/// Row shown in the users grid. Deliberately carries NO password hash -
/// credentials never leave the service layer.
/// </summary>
public record UserListItem(
    int UserId,
    string Username,
    string FullName,
    string Role,
    bool IsActive,
    DateTime CreatedAt);
