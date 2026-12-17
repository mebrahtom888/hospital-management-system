using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Repositories;

public interface IAdmissionRepository : IRepository<Admission>
{
    /// <summary>Grid list with patient names resolved in SQL, newest first.</summary>
    Task<IReadOnlyList<AdmissionListItem>> ListWithNamesAsync();

    /// <summary>Search by patient name, ward, room number or status.</summary>
    Task<IReadOnlyList<AdmissionListItem>> SearchWithNamesAsync(string term);

    /// <summary>The patient's current (not yet discharged) admission, if any.</summary>
    Task<Admission?> FindActiveAsync(int patientId, int excludeAdmissionId = 0);

    /// <summary>Active admission currently occupying the given ward + room, if any.</summary>
    Task<AdmissionListItem?> FindActiveInRoomAsync(
        string ward, string roomNumber, int excludeAdmissionId = 0);

    Task<bool> PatientExistsAsync(int patientId);
}
