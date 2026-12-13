using HospitalManagementSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Reads dashboard counters and recent activity straight from SQL Server
/// using asynchronous EF Core queries.
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly HmsDbContext _db;

    public DashboardService(HmsDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardStats> GetStatsAsync()
    {
        // Sequential awaits: an EF Core DbContext is not safe for parallel queries.
        var totalPatients = await _db.Patients.CountAsync();
        var totalDoctors = await _db.Doctors.CountAsync();
        var totalAppointments = await _db.Appointments.CountAsync();
        var currentAdmissions = await _db.Admissions.CountAsync(a => a.DischargeDate == null);

        return new DashboardStats(totalPatients, totalDoctors, totalAppointments, currentAdmissions);
    }

    public async Task<IReadOnlyList<RecentAppointmentDto>> GetRecentAppointmentsAsync(int limit = 8)
    {
        var rows = await _db.Appointments
            .AsNoTracking()
            .OrderByDescending(a => a.AppointmentDateTime)
            .Take(limit)
            .Select(a => new RecentAppointmentDto(
                a.AppointmentDateTime,
                a.Patient.FullName,
                a.Doctor.FullName,
                a.Status))
            .ToListAsync();

        return rows;
    }

    public async Task<IReadOnlyList<RecentPaymentDto>> GetRecentPaymentsAsync(int limit = 8)
    {
        var rows = await _db.Payments
            .AsNoTracking()
            .OrderByDescending(p => p.PaymentDate)
            .Take(limit)
            .Select(p => new RecentPaymentDto(
                p.PaymentDate,
                p.Bill.Patient.FullName,
                p.Bill.ServiceDescription,
                p.AmountPaid,
                p.PaymentMethod))
            .ToListAsync();

        return rows;
    }
}
