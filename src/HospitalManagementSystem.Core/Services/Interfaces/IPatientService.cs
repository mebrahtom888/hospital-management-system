using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Business logic for patient registration, search, update and deletion.
/// </summary>
public interface IPatientService
{
    /// <summary>All patients ordered by name (for the grid).</summary>
    Task<IReadOnlyList<Patient>> GetAllAsync();

    /// <summary>Search by ID, name or phone; empty text returns everything.</summary>
    Task<IReadOnlyList<Patient>> SearchAsync(string? term);

    /// <summary>Validates and inserts (isNew) or updates an existing patient.</summary>
    Task<ServiceResult<Patient>> SaveAsync(Patient patient, bool isNew);

    /// <summary>Deletes a patient, but only when no medical/billing history exists.</summary>
    Task<ServiceResult> DeleteAsync(int patientId);

    /// <summary>360-degree summary of a patient's appointments, admissions and bills.</summary>
    Task<PatientSummaryDto?> GetSummaryAsync(int patientId);

    /// <summary>Finds potential duplicate patients by phone or name + date of birth.</summary>
    Task<IReadOnlyList<Patient>> FindPotentialDuplicatesAsync(
        string fullName, DateTime dateOfBirth, string phoneNumber, int excludePatientId = 0);
}
