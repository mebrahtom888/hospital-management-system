namespace HospitalManagementSystem.Models;

/// <summary>
/// Doctor working in a department. One doctor can have many appointments.
/// </summary>
public class Doctor
{
    public int DoctorId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public List<Appointment> Appointments { get; set; } = new();
}
