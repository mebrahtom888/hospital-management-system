using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Repositories;

/// <summary>How many related records a patient already has.</summary>
public record PatientRelations(int Appointments, int Admissions, int Bills)
{
    public bool HasAny => Appointments + Admissions + Bills > 0;
}

public interface IPatientRepository : IRepository<Patient>
{
    /// <summary>Search by patient ID, full name or phone number.</summary>
    Task<IReadOnlyList<Patient>> SearchAsync(string term);

    /// <summary>Counts of appointments / admissions / bills used to protect deletes.</summary>
    Task<PatientRelations> GetRelationsAsync(int patientId);
}
