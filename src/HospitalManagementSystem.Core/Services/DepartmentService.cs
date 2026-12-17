using System.Data.Common;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

public class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departments;

    public DepartmentService(IDepartmentRepository departments)
    {
        _departments = departments;
    }

    public async Task<IReadOnlyList<DepartmentListItem>> GetAllAsync()
        => await BuildListAsync(_departments.ListAsync());

    public async Task<IReadOnlyList<DepartmentListItem>> SearchAsync(string? term)
    {
        return string.IsNullOrWhiteSpace(term)
            ? await GetAllAsync()
            : await BuildListAsync(_departments.SearchAsync(term.Trim()));
    }

    public async Task<ServiceResult<Department>> SaveAsync(Department department, bool isNew)
    {
        if (!Permissions.CanManageMasterData)
        {
            return ServiceResult<Department>.Fail(
                Permissions.AdminOnly(isNew ? "add departments" : "edit departments"));
        }

        var validationError = Validate(department);
        if (validationError is not null)
        {
            return ServiceResult<Department>.Fail(validationError);
        }

        department.Name = department.Name.Trim();
        department.Description = string.IsNullOrWhiteSpace(department.Description)
            ? null
            : department.Description.Trim();
        department.Location = string.IsNullOrWhiteSpace(department.Location)
            ? null
            : department.Location.Trim();

        try
        {
            // Friendly pre-check so the user is not shown a raw SQL
            // "Violation of UNIQUE KEY constraint" message.
            if (await _departments.NameExistsAsync(department.Name, department.DepartmentId))
            {
                return ServiceResult<Department>.Fail(
                    $"A department named '{department.Name}' already exists. Choose a different name.");
            }

            if (isNew)
            {
                await _departments.AddAsync(department);
            }
            else
            {
                var existing = await _departments.FindAsync(department.DepartmentId);
                if (existing is null)
                {
                    return ServiceResult<Department>.Fail(
                        "This department no longer exists - it may have been deleted by another user.");
                }

                existing.Name = department.Name;
                existing.Description = department.Description;
                existing.Location = department.Location;
            }

            await _departments.SaveChangesAsync();
            AppLogger.Audit(isNew ? "Department.Create" : "Department.Update", $"departmentId={department.DepartmentId} name='{department.Name}'");
            return ServiceResult<Department>.Ok(department);
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult<Department>.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult<Department>.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> DeleteAsync(int departmentId)
    {
        if (!Permissions.CanManageMasterData)
        {
            return ServiceResult.Fail(Permissions.AdminOnly("delete departments"));
        }

        try
        {
            var department = await _departments.FindAsync(departmentId);
            if (department is null)
            {
                return ServiceResult.Fail("This department no longer exists.");
            }

            var doctorCounts = await _departments.GetDoctorCountsAsync();
            var doctors = doctorCounts.TryGetValue(departmentId, out var count) ? count : 0;

            if (doctors > 0)
            {
                return ServiceResult.Fail(
                    "This department cannot be deleted because doctors are still assigned to it:\n\n" +
                    $"  • Doctors: {doctors}\n\n" +
                    "Move or delete those doctors first.");
            }

            _departments.Remove(department);
            await _departments.SaveChangesAsync();
            AppLogger.Audit("Department.Delete", $"departmentId={departmentId} name='{department.Name}'");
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

    private async Task<IReadOnlyList<DepartmentListItem>> BuildListAsync(
        Task<IReadOnlyList<Department>> departmentsTask)
    {
        var departments = await departmentsTask;
        var counts = await _departments.GetDoctorCountsAsync();

        return departments
            .Select(d => new DepartmentListItem(
                d.DepartmentId,
                d.Name,
                d.Location,
                d.Description,
                counts.TryGetValue(d.DepartmentId, out var n) ? n : 0))
            .ToList();
    }

    private static string? Validate(Department d)
    {
        if (string.IsNullOrWhiteSpace(d.Name))
        {
            return "Department name is required.";
        }

        if (d.Name.Trim().Length > 100)
        {
            return "Department name cannot exceed 100 characters.";
        }

        if (d.Location is not null && d.Location.Trim().Length > 100)
        {
            return "Location cannot exceed 100 characters.";
        }

        if (d.Description is not null && d.Description.Trim().Length > 250)
        {
            return "Description cannot exceed 250 characters.";
        }

        return null;
    }
}
