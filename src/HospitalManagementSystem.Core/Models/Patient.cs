namespace HospitalManagementSystem.Models;

/// <summary>
/// Registered patient. A patient can have many appointments,
/// multiple admissions over time, and multiple bills.
/// </summary>
public class Patient
{
    public const string GenderMale = "Male";
    public const string GenderFemale = "Female";
    public const string GenderOther = "Other";

    public int PatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Address { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;

    public List<Appointment> Appointments { get; set; } = new();
    public List<Admission> Admissions { get; set; } = new();
    public List<Bill> Bills { get; set; } = new();
}
