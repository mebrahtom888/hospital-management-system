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
            return ServiceResult<Patient>.Ok(patient);
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult<Patient>.Fail(DescribeDatabaseError(ex));
        }
        catch (DbException ex)
        {
            // SQL Server unreachable / timed out / login failed.
            return ServiceResult<Patient>.Fail(DescribeConnectionError(ex));
        }
    }

    public async Task<ServiceResult> DeleteAsync(int patientId)
    {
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
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult.Fail(DescribeDatabaseError(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult.Fail(DescribeConnectionError(ex));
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

    private static string DescribeDatabaseError(Exception ex)
    {
        var detail = Truncate(ex.InnerException?.Message ?? ex.Message, 250);
        return $"A database error occurred while saving:\n{detail}";
    }

    private static string DescribeConnectionError(DbException ex)
    {
        return "Cannot reach the database server.\n\n" +
               "Check that SQL Server is running:\n" +
               "    sudo docker compose up -d\n\n" +
               $"Detail: {Truncate(ex.Message, 200)}";
    }

    private static string Truncate(string value, int maxLength)
    {
        value = value.Trim();
        return value.Length > maxLength ? value[..maxLength] + "..." : value;
    }
}
