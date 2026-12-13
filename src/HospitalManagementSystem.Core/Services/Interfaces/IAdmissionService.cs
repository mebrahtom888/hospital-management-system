using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Business logic for patient admissions. Rules:
/// a patient may have only one active (not yet discharged) admission at a
/// time, and only active admissions can be edited or discharged -
/// discharged rows are historical records.
/// </summary>
public interface IAdmissionService
{
    /// <summary>All admissions with patient names, newest first.</summary>
    Task<IReadOnlyList<AdmissionListItem>> GetAllAsync();

    /// <summary>Search by patient name, ward, room number or status.</summary>
    Task<IReadOnlyList<AdmissionListItem>> SearchAsync(string? term);

    /// <summary>Patients for the selection dropdown (ordered by name).</summary>
    Task<IReadOnlyList<SelectionOption>> GetPatientsAsync();

    /// <summary>Validates and inserts (isNew) or updates an active admission.</summary>
    Task<ServiceResult<Admission>> SaveAsync(Admission admission, bool isNew);

    /// <summary>Sets the discharge date of an active admission.</summary>
    Task<ServiceResult> DischargeAsync(int admissionId, DateTime dischargeDate);
}
