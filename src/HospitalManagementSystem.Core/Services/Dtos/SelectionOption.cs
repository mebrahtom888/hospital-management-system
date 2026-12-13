namespace HospitalManagementSystem.Services;

/// <summary>
/// Minimal id + display text pair for selection dropdowns (patients,
/// doctors). Keeps entity navigation properties away from the UI.
/// </summary>
public record SelectionOption(int Id, string Name);
