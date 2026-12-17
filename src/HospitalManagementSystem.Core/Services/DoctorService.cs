using System.Data.Common;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

public class DoctorService : IDoctorService
{
    private readonly IDoctorRepository _doctors;
    private readonly IDepartmentRepository _departments;

    public DoctorService(IDoctorRepository doctors, IDepartmentRepository departments)
    {
        _doctors = doctors;
        _departments = departments;
    }

    public async Task<IReadOnlyList<DoctorListItem>> GetAllAsync()
    {
        var doctors = await _doctors.ListWithDepartmentAsync();
        return doctors.Select(ToListItem).ToList();
    }

    public async Task<IReadOnlyList<DoctorListItem>> SearchAsync(string? term)
    {
        var doctors = string.IsNullOrWhiteSpace(term)
            ? await _doctors.ListWithDepartmentAsync()
            : await _doctors.SearchWithDepartmentAsync(term.Trim());

        return doctors.Select(ToListItem).ToList();
    }

    public Task<IReadOnlyList<Department>> GetDepartmentsAsync() => _departments.ListAsync();

    public async Task<ServiceResult<Doctor>> SaveAsync(Doctor doctor, bool isNew)
    {
        if (!Permissions.CanManageMasterData)
        {
            return ServiceResult<Doctor>.Fail(
                Permissions.AdminOnly(isNew ? "add doctors" : "edit doctors"));
        }

        var validationError = Validate(doctor);
        if (validationError is not null)
        {
            return ServiceResult<Doctor>.Fail(validationError);
        }

        doctor.FullName = doctor.FullName.Trim();
        doctor.Specialization = doctor.Specialization.Trim();
        doctor.PhoneNumber = doctor.PhoneNumber.Trim();
        doctor.Email = doctor.Email.Trim();

        try
        {
            // DepartmentId 0 (nothing selected) and deleted departments both
            // fail here with one clear message.
            if (await _departments.FindAsync(doctor.DepartmentId) is null)
            {
                return ServiceResult<Doctor>.Fail("Please select a department.");
            }

            if (await _doctors.EmailExistsAsync(doctor.Email, isNew ? 0 : doctor.DoctorId))
            {
                return ServiceResult<Doctor>.Fail(
                    $"A doctor with e-mail '{doctor.Email}' already exists. Use a different e-mail address.");
            }

            if (isNew)
            {
                await _doctors.AddAsync(doctor);
            }
            else
            {
                var existing = await _doctors.FindAsync(doctor.DoctorId);
                if (existing is null)
                {
                    return ServiceResult<Doctor>.Fail(
                        "This doctor no longer exists - it may have been deleted by another user.");
                }

                existing.FullName = doctor.FullName;
                existing.Specialization = doctor.Specialization;
                existing.PhoneNumber = doctor.PhoneNumber;
                existing.Email = doctor.Email;
                existing.DepartmentId = doctor.DepartmentId;
            }

            await _doctors.SaveChangesAsync();
            AppLogger.Audit(isNew ? "Doctor.Create" : "Doctor.Update", $"doctorId={doctor.DoctorId} name='{doctor.FullName}'");
            return ServiceResult<Doctor>.Ok(doctor);
        }
        catch (DbUpdateException ex)
        {
            // Most common case: a duplicate e-mail address (unique index).
            return ServiceResult<Doctor>.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult<Doctor>.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> DeleteAsync(int doctorId)
    {
        if (!Permissions.CanManageMasterData)
        {
            return ServiceResult.Fail(Permissions.AdminOnly("delete doctors"));
        }

        try
        {
            var doctor = await _doctors.FindAsync(doctorId);
            if (doctor is null)
            {
                return ServiceResult.Fail("This doctor no longer exists.");
            }

            var appointments = await _doctors.GetAppointmentsCountAsync(doctorId);
            if (appointments > 0)
            {
                return ServiceResult.Fail(
                    "This doctor cannot be deleted because their appointment history must be kept:\n\n" +
                    $"  • Appointments: {appointments}");
            }

            _doctors.Remove(doctor);
            await _doctors.SaveChangesAsync();
            AppLogger.Audit("Doctor.Delete", $"doctorId={doctorId} name='{doctor.FullName}'");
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

    private static string? Validate(Doctor d)
    {
        if (string.IsNullOrWhiteSpace(d.FullName))
        {
            return "Full name is required.";
        }

        if (d.FullName.Trim().Length > 100)
        {
            return "Full name cannot exceed 100 characters.";
        }

        if (string.IsNullOrWhiteSpace(d.Specialization))
        {
            return "Specialization is required.";
        }

        if (d.Specialization.Trim().Length > 100)
        {
            return "Specialization cannot exceed 100 characters.";
        }

        if (!ValidationHelper.IsValidPhone(d.PhoneNumber))
        {
            return "Enter a valid phone number (7-15 digits).";
        }

        if (!ValidationHelper.IsValidEmail(d.Email))
        {
            return "Enter a valid e-mail address.";
        }

        return null;
    }

    private static DoctorListItem ToListItem(Doctor d) => new(
        d.DoctorId,
        d.FullName,
        d.Specialization,
        d.PhoneNumber,
        d.Email,
        d.DepartmentId,
        d.Department?.Name ?? string.Empty);
}
