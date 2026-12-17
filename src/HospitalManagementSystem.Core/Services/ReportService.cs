using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

public class ReportService : IReportService
{
    private readonly HmsDbContext _db;

    public ReportService(HmsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<StatusCountRow>> GetAppointmentStatusReportAsync(DateTime from, DateTime to)
    {
        var (start, end) = Normalize(from, to);

        var rows = await _db.Appointments
            .Where(a => a.AppointmentDateTime >= start && a.AppointmentDateTime < end)
            .GroupBy(a => a.Status)
            .Select(g => new StatusCountRow(g.Key, g.Count()))
            .ToListAsync();

        // Display order: Scheduled, Completed, Cancelled (in memory - only 3 rows).
        var order = new[] { Appointment.StatusScheduled, Appointment.StatusCompleted, Appointment.StatusCancelled };
        return rows.OrderBy(r => Array.IndexOf(order, r.Status)).ToList();
    }

    public async Task<IReadOnlyList<DoctorWorkloadRow>> GetDoctorWorkloadReportAsync(DateTime from, DateTime to)
    {
        var (start, end) = Normalize(from, to);

        var rows = await _db.Doctors
            .Select(d => new DoctorWorkloadRow(
                d.FullName,
                d.Department != null ? d.Department.Name : string.Empty,
                d.Appointments.Count(a => a.AppointmentDateTime >= start && a.AppointmentDateTime < end),
                d.Appointments.Count(a => a.Status == Appointment.StatusScheduled
                                          && a.AppointmentDateTime >= start && a.AppointmentDateTime < end),
                d.Appointments.Count(a => a.Status == Appointment.StatusCompleted
                                          && a.AppointmentDateTime >= start && a.AppointmentDateTime < end),
                d.Appointments.Count(a => a.Status == Appointment.StatusCancelled
                                          && a.AppointmentDateTime >= start && a.AppointmentDateTime < end)))
            .ToListAsync();

        return rows.OrderByDescending(r => r.Total)
                   .ThenBy(r => r.DoctorName)
                   .ToList();
    }

    public async Task<IReadOnlyList<DepartmentSummaryRow>> GetDepartmentReportAsync(DateTime from, DateTime to)
    {
        var (start, end) = Normalize(from, to);

        // Two simple queries instead of one nested aggregate: SQL Server
        // rejects SUM(COUNT(...)) (error 130), so the department->appointments
        // totals are grouped by department first and joined in memory.
        var appointmentCounts = await _db.Appointments
            .Where(a => a.AppointmentDateTime >= start && a.AppointmentDateTime < end)
            .GroupBy(a => a.Doctor.DepartmentId)
            .Select(g => new { DepartmentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.DepartmentId, x => x.Count);

        var departments = await _db.Departments
            .Select(d => new
            {
                d.DepartmentId,
                d.Name,
                d.Location,
                Doctors = d.Doctors.Count
            })
            .ToListAsync();

        return departments
            .Select(d => new DepartmentSummaryRow(
                d.Name,
                d.Location ?? string.Empty,
                d.Doctors,
                appointmentCounts.TryGetValue(d.DepartmentId, out var count) ? count : 0))
            .OrderByDescending(r => r.Appointments)
            .ThenBy(r => r.DepartmentName)
            .ToList();
    }

    public async Task<IReadOnlyList<RevenueRow>> GetRevenueReportAsync(DateTime from, DateTime to)
    {
        var (start, end) = Normalize(from, to);

        var rows = await _db.Payments
            .Where(p => p.PaymentDate >= start && p.PaymentDate < end)
            .GroupBy(p => p.PaymentMethod)
            .Select(g => new RevenueRow(g.Key, g.Count(), g.Sum(p => p.AmountPaid)))
            .ToListAsync();

        return rows.OrderByDescending(r => r.TotalPaid).ToList();
    }

    public async Task<IReadOnlyList<AdmissionSummaryRow>> GetAdmissionReportAsync(DateTime from, DateTime to)
    {
        var (start, end) = Normalize(from, to);

        var rows = await _db.Admissions
            .AsNoTracking()
            .Where(a => (a.AdmissionDate >= start && a.AdmissionDate < end) || a.DischargeDate == null)
            .Select(a => new
            {
                a.Ward,
                a.AdmissionDate,
                a.DischargeDate
            })
            .ToListAsync();

        var today = DateTime.Today;

        return rows
            .GroupBy(a => a.Ward)
            .Select(g =>
            {
                var inPeriod = g.Count(a => a.AdmissionDate >= start && a.AdmissionDate < end);
                var active = g.Count(a => a.DischargeDate == null);
                var discharged = g.Count(a => a.DischargeDate >= start && a.DischargeDate < end);
                var avgDays = g.Average(a =>
                {
                    var endDate = (a.DischargeDate ?? today).Date;
                    return Math.Max(1, (endDate - a.AdmissionDate.Date).Days + 1);
                });

                return new AdmissionSummaryRow(
                    g.Key,
                    inPeriod,
                    active,
                    discharged,
                    Math.Round(avgDays, 1));
            })
            .OrderByDescending(r => r.CurrentlyActive)
            .ThenByDescending(r => r.AdmissionsInPeriod)
            .ThenBy(r => r.Ward)
            .ToList();
    }

    public async Task<IReadOnlyList<OutstandingBillRow>> GetOutstandingBillsReportAsync()
    {
        var today = DateTime.Today;

        var rows = await _db.Bills
            .AsNoTracking()
            .Where(b => b.Status != Bill.StatusPaid)
            .Select(b => new
            {
                b.BillId,
                b.BillDate,
                PatientName = b.Patient.FullName,
                b.ServiceDescription,
                b.TotalAmount,
                PaidAmount = b.Payments.Sum(p => p.AmountPaid),
                b.Status
            })
            .ToListAsync();

        return rows
            .Select(b => new OutstandingBillRow(
                b.BillId,
                b.BillDate,
                b.PatientName,
                b.ServiceDescription,
                b.TotalAmount,
                b.PaidAmount,
                b.TotalAmount - b.PaidAmount,
                b.Status,
                Math.Max(0, (today - b.BillDate.Date).Days)))
            .OrderByDescending(r => r.OutstandingBalance)
            .ThenBy(r => r.BillDate)
            .ToList();
    }

    public async Task<ReportSummary> GetSummaryAsync(DateTime from, DateTime to)
    {
        var (start, end) = Normalize(from, to);

        var totalPatients = await _db.Patients.CountAsync();
        var totalDoctors = await _db.Doctors.CountAsync();

        var appointmentsInPeriod = await _db.Appointments
            .CountAsync(a => a.AppointmentDateTime >= start && a.AppointmentDateTime < end);

        // Nullable projection: SQL SUM of an empty set is NULL -> 0.
        var billedInPeriod = await _db.Bills
            .Where(b => b.BillDate >= start && b.BillDate < end)
            .SumAsync(b => (decimal?)b.TotalAmount) ?? 0m;

        var collectedInPeriod = await _db.Payments
            .Where(p => p.PaymentDate >= start && p.PaymentDate < end)
            .SumAsync(p => (decimal?)p.AmountPaid) ?? 0m;

        var totalBilled = await _db.Bills.SumAsync(b => (decimal?)b.TotalAmount) ?? 0m;
        var totalPaid = await _db.Payments.SumAsync(p => (decimal?)p.AmountPaid) ?? 0m;

        return new ReportSummary(
            totalPatients,
            totalDoctors,
            appointmentsInPeriod,
            billedInPeriod,
            collectedInPeriod,
            totalBilled - totalPaid);
    }

    /// <summary>
    /// Inclusive date range: [from 00:00, day-after-to 00:00). A reversed
    /// range is treated as a single day so the UI can never produce an
    /// invalid window.
    /// </summary>
    private static (DateTime Start, DateTime End) Normalize(DateTime from, DateTime to)
    {
        var start = from.Date;
        var end = to.Date < start ? start.AddDays(1) : to.Date.AddDays(1);
        return (start, end);
    }
}
