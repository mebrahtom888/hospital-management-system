using System.Data.Common;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

public class PatientService : IPatientService
{
    private readonly IPatientRepository _patients;

    public PatientService(IPatientRepository patients)
    {
        _patients = patients;
    }

    public Task<IReadOnlyList<Patient>> GetAllAsync() => _patients.ListAsync();

    public async Task<IReadOnlyList<Patient>> SearchAsync(string? term)
    {
        return string.IsNullOrWhiteSpace(term)
            ? await _patients.ListAsync()
            : await _patients.SearchAsync(term.Trim());
    }

    public Task<PatientSummaryDto?> GetSummaryAsync(int patientId)
        => _patients.GetSummaryAsync(patientId);

    public Task<IReadOnlyList<Patient>> FindPotentialDuplicatesAsync(
        string fullName, DateTime dateOfBirth, string phoneNumber, int excludePatientId = 0)
        => _patients.FindPotentialDuplicatesAsync(fullName, dateOfBirth, phoneNumber, excludePatientId);

    public async Task<ServiceResult<Patient>> SaveAsync(Patient patient, bool isNew)
    {
        var validationError = Validate(patient);
        if (validationError is not null)
        {
            return ServiceResult<Patient>.Fail(validationError);
        }

        patient.FullName = patient.FullName.Trim();
        patient.Address = patient.Address.Trim();
        patient.PhoneNumber = patient.PhoneNumber.Trim();

        try
        {
            if (isNew)
            {
                patient.RegistrationDate = DateTime.Now;
                await _patients.AddAsync(patient);
            }
            else
            {
                var existing = await _patients.FindAsync(patient.PatientId);
                if (existing is null)
                {
                    return ServiceResult<Patient>.Fail(
                        "This patient no longer exists - it may have been deleted by another user.");
                }

                existing.FullName = patient.FullName;
                existing.Gender = patient.Gender;
                existing.DateOfBirth = patient.DateOfBirth.Date;
                existing.Address = patient.Address;
                existing.PhoneNumber = patient.PhoneNumber;
                // RegistrationDate is intentionally left unchanged.
            }

            await _patients.SaveChangesAsync();
            AppLogger.Audit(isNew ? "Patient.Create" : "Patient.Update", $"patientId={patient.PatientId} name='{patient.FullName}'");
            return ServiceResult<Patient>.Ok(patient);
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult<Patient>.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            // SQL Server unreachable / timed out / login failed.
            return ServiceResult<Patient>.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> DeleteAsync(int patientId)
    {
        if (!Permissions.CanDeletePatients)
        {
            return ServiceResult.Fail(Permissions.AdminOnly("delete patients"));
        }

        try
        {
            var patient = await _patients.FindAsync(patientId);
            if (patient is null)
            {
                return ServiceResult.Fail("This patient no longer exists.");
            }

            // Foreign keys use DeleteBehavior.Restrict, so we explain the reason
            // ourselves instead of letting SQL Server fail with a technical error.
            var relations = await _patients.GetRelationsAsync(patientId);
            if (relations.HasAny)
            {
                return ServiceResult.Fail(
                    "This patient cannot be deleted because their history must be kept:\n\n" +
                    $"  • Appointments: {relations.Appointments}\n" +
                    $"  • Admissions:   {relations.Admissions}\n" +
                    $"  • Bills:        {relations.Bills}");
            }

            _patients.Remove(patient);
            await _patients.SaveChangesAsync();
            AppLogger.Audit("Patient.Delete", $"patientId={patientId} name='{patient.FullName}'");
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

    private static string? Validate(Patient p)
    {
        if (string.IsNullOrWhiteSpace(p.FullName))
        {
            return "Full name is required.";
        }

        if (p.FullName.Trim().Length > 100)
        {
            return "Full name cannot exceed 100 characters.";
        }

        if (string.IsNullOrWhiteSpace(p.Gender))
        {
            return "Gender is required.";
        }

        if (p.Gender is not (Patient.GenderMale or Patient.GenderFemale or Patient.GenderOther))
        {
            return "Gender must be Male, Female or Other.";
        }

        if (p.DateOfBirth == default)
        {
            return "Date of birth is required.";
        }

        if (!ValidationHelper.IsInRange(p.DateOfBirth, new DateTime(1900, 1, 1), DateTime.Today))
        {
            return "Date of birth must be between 1900-01-01 and today.";
        }

        if (string.IsNullOrWhiteSpace(p.Address))
        {
            return "Address is required.";
        }

        if (p.Address.Trim().Length > 250)
        {
            return "Address cannot exceed 250 characters.";
        }

        if (!ValidationHelper.IsValidPhone(p.PhoneNumber))
        {
            return "Enter a valid phone number (7-15 digits).";
        }

        return null;
    }
}
