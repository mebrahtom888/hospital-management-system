namespace HospitalManagementSystem.Models;

/// <summary>
/// Hospital department (Pediatrics, Surgery, Laboratory, Cardiology, ...).
/// One department can have many doctors.
/// </summary>
public class Department
{
    public int DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }

    public List<Doctor> Doctors { get; set; } = new();
}
