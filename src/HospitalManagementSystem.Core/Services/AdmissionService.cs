using System.Data.Common;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

public class AdmissionService : IAdmissionService
{
    private readonly IAdmissionRepository _admissions;
    private readonly IPatientRepository _patients;

    public AdmissionService(IAdmissionRepository admissions, IPatientRepository patients)
    {
        _admissions = admissions;
        _patients = patients;
    }

    public Task<IReadOnlyList<AdmissionListItem>> GetAllAsync()
        => _admissions.ListWithNamesAsync();

    public async Task<IReadOnlyList<AdmissionListItem>> SearchAsync(string? term)
    {
        return string.IsNullOrWhiteSpace(term)
            ? await _admissions.ListWithNamesAsync()
            : await _admissions.SearchWithNamesAsync(term.Trim());
    }

    public async Task<IReadOnlyList<SelectionOption>> GetPatientsAsync()
    {
        var patients = await _patients.ListAsync();
        return patients.Select(p => new SelectionOption(p.PatientId, p.FullName)).ToList();
    }

    public async Task<ServiceResult<Admission>> SaveAsync(Admission admission, bool isNew)
    {
        var validationError = Validate(admission, isNew);
        if (validationError is not null)
        {
            return ServiceResult<Admission>.Fail(validationError);
        }

        admission.Ward = admission.Ward.Trim();
        admission.RoomNumber = admission.RoomNumber.Trim();
        admission.Notes = string.IsNullOrWhiteSpace(admission.Notes)
            ? null
            : admission.Notes.Trim();

        try
        {
            if (!await _admissions.PatientExistsAsync(admission.PatientId))
            {
                return ServiceResult<Admission>.Fail("The selected patient no longer exists.");
            }

            if (isNew)
            {
                // One active admission per patient (checked again in the DB
                // only by application logic - the schema allows re-admission
                // history, so this rule lives here).
                var active = await _admissions.FindActiveAsync(admission.PatientId);
                if (active is not null)
                {
                    return ServiceResult<Admission>.Fail(
                        "This patient is already admitted and cannot be admitted twice at the same time.\n\n" +
                        $"  • Admission #{active.AdmissionId}: {active.Ward}, room {active.RoomNumber} " +
                        $"since {active.AdmissionDate:yyyy-MM-dd}\n\n" +
                        "Discharge the current admission first.");
                }

                admission.DischargeDate = null; // a new admission is always active
                var roomConflict = await _admissions.FindActiveInRoomAsync(
                    admission.Ward, admission.RoomNumber);
                if (roomConflict is not null)
                {
                    return ServiceResult<Admission>.Fail(
                        $"Room {admission.Ward} / {admission.RoomNumber} is already occupied by {roomConflict.PatientName} " +
                        $"(Admission #{roomConflict.AdmissionId}). Choose a free room or discharge the current occupant first.");
                }

                await _admissions.AddAsync(admission);
            }
            else
            {
                var existing = await _admissions.FindAsync(admission.AdmissionId);
                if (existing is null)
                {
                    return ServiceResult<Admission>.Fail(
                        "This admission no longer exists - it may have been removed by another user.");
                }

                if (!existing.IsActive)
                {
                    return ServiceResult<Admission>.Fail(
                        $"This patient was discharged on {existing.DischargeDate:yyyy-MM-dd} - " +
                        "discharged admissions are historical records and cannot be edited.");
                }

                if (existing.PatientId != admission.PatientId)
                {
                    // Changing the patient re-runs the one-active-admission
                    // rule for the new patient.
                    var active = await _admissions.FindActiveAsync(
                        admission.PatientId, excludeAdmissionId: existing.AdmissionId);
                    if (active is not null)
                    {
                        return ServiceResult<Admission>.Fail(
                            "The new patient already has an active admission and cannot be assigned here.");
                    }
                }

                var roomConflict = await _admissions.FindActiveInRoomAsync(
                    admission.Ward, admission.RoomNumber, excludeAdmissionId: existing.AdmissionId);
                if (roomConflict is not null)
                {
                    return ServiceResult<Admission>.Fail(
                        $"Room {admission.Ward} / {admission.RoomNumber} is already occupied by {roomConflict.PatientName} " +
                        $"(Admission #{roomConflict.AdmissionId}).");
                }

                existing.PatientId = admission.PatientId;
                existing.AdmissionDate = admission.AdmissionDate;
                existing.Ward = admission.Ward;
                existing.RoomNumber = admission.RoomNumber;
                existing.Notes = admission.Notes;
                // DischargeDate is only ever set through DischargeAsync.
            }

            await _admissions.SaveChangesAsync();
            AppLogger.Audit(isNew ? "Admission.Admit" : "Admission.Update",
                $"admissionId={admission.AdmissionId} patientId={admission.PatientId} ward='{admission.Ward}' room='{admission.RoomNumber}'");
            return ServiceResult<Admission>.Ok(admission);
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult<Admission>.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult<Admission>.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> DischargeAsync(int admissionId, DateTime dischargeDate)
    {
        try
        {
            var admission = await _admissions.FindAsync(admissionId);
            if (admission is null)
            {
                return ServiceResult.Fail("This admission no longer exists.");
            }

            if (!admission.IsActive)
            {
                return ServiceResult.Fail(
                    $"This patient was already discharged on {admission.DischargeDate:yyyy-MM-dd}.");
            }

            if (dischargeDate.Date < admission.AdmissionDate.Date)
            {
                return ServiceResult.Fail(
                    "The discharge date cannot be before the admission date " +
                    $"({admission.AdmissionDate:yyyy-MM-dd}).");
            }

            // Same-day discharge: clamp so the CHECK constraint
            // (DischargeDate >= AdmissionDate) always holds.
            var discharge = dischargeDate.Date + DateTime.Now.TimeOfDay;
            if (discharge < admission.AdmissionDate)
            {
                discharge = admission.AdmissionDate;
            }

            admission.DischargeDate = discharge;
            await _admissions.SaveChangesAsync();
            AppLogger.Audit("Admission.Discharge", $"admissionId={admissionId} dischargeDate='{discharge:yyyy-MM-dd HH:mm}'");
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Connection(ex));
        }
    }

    // ------------------------------------------------------------------ rules

    private static string? Validate(Admission a, bool isNew)
    {
        if (a.PatientId <= 0)
        {
            return "Please select a patient.";
        }

        if (a.AdmissionDate == default)
        {
            return "Admission date is required.";
        }

        if (a.AdmissionDate.Year < 1900 || a.AdmissionDate.Year > 2100)
        {
            return "Admission date must be between 1900 and 2100.";
        }

        if (string.IsNullOrWhiteSpace(a.Ward))
        {
            return "Ward is required.";
        }

        if (a.Ward.Trim().Length > 50)
        {
            return "Ward cannot exceed 50 characters.";
        }

        if (string.IsNullOrWhiteSpace(a.RoomNumber))
        {
            return "Room number is required.";
        }

        if (a.RoomNumber.Trim().Length > 20)
        {
            return "Room number cannot exceed 20 characters.";
        }

        if (a.Notes is not null && a.Notes.Trim().Length > 500)
        {
            return "Notes cannot exceed 500 characters.";
        }

        if (!isNew && a.DischargeDate is not null)
        {
            return "Use the Discharge action to end an admission.";
        }

        return null;
    }
}
