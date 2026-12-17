using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace HospitalManagementSystem.Repositories;

public class AdmissionRepository : BaseRepository<Admission>, IAdmissionRepository
{
    public AdmissionRepository(HmsDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<AdmissionListItem>> ListWithNamesAsync()
        => await Set.AsNoTracking()
                   .OrderByDescending(a => a.AdmissionDate)
                   .Select(Project)
                   .ToListAsync();

    public async Task<IReadOnlyList<AdmissionListItem>> SearchWithNamesAsync(string term)
        => await Set.AsNoTracking()
                   .Where(a => a.Patient.FullName.Contains(term)
                               || a.Ward.Contains(term)
                               || a.RoomNumber.Contains(term)
                               || (a.DischargeDate == null ? "Active" : "Discharged").Contains(term))
                   .OrderByDescending(a => a.AdmissionDate)
                   .Select(Project)
                   .ToListAsync();

    public async Task<Admission?> FindActiveAsync(int patientId, int excludeAdmissionId = 0)
        => await Set.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.PatientId == patientId
                                               && a.DischargeDate == null
                                               && a.AdmissionId != excludeAdmissionId);

    public async Task<AdmissionListItem?> FindActiveInRoomAsync(
        string ward, string roomNumber, int excludeAdmissionId = 0)
    {
        var normWard = ward.Trim().ToLower();
        var normRoom = roomNumber.Trim().ToLower();

        return await Set.AsNoTracking()
            .Where(a => a.DischargeDate == null
                        && a.AdmissionId != excludeAdmissionId
                        && a.Ward.ToLower() == normWard
                        && a.RoomNumber.ToLower() == normRoom)
            .Select(Project)
            .FirstOrDefaultAsync();
    }

    public Task<bool> PatientExistsAsync(int patientId)
        => Context.Patients.AnyAsync(p => p.PatientId == patientId);

    /// <summary>
    /// Ordering must happen BEFORE the projection: EF Core cannot translate
    /// OrderBy over a constructor call.
    /// </summary>
    private static Expression<Func<Admission, AdmissionListItem>> Project = a =>
        new AdmissionListItem(
            a.AdmissionId,
            a.PatientId,
            a.Patient.FullName,
            a.AdmissionDate,
            a.DischargeDate,
            a.Ward,
            a.RoomNumber,
            a.Notes,
            a.DischargeDate == null);
}
