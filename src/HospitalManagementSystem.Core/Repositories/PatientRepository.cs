using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Repositories;

public class PatientRepository : BaseRepository<Patient>, IPatientRepository
{
    public PatientRepository(HmsDbContext context) : base(context)
    {
    }

    /// <summary>Grid list, always ordered by patient name.</summary>
    public override async Task<IReadOnlyList<Patient>> ListAsync()
        => await Set.AsNoTracking()
                    .OrderBy(p => p.FullName)
                    .ToListAsync();

    public async Task<IReadOnlyList<Patient>> SearchAsync(string term)
    {
        var query = Set.AsNoTracking();

        if (int.TryParse(term, out var id))
        {
            // A numeric term can match the ID or appear inside name/phone.
            query = query.Where(p => p.PatientId == id
                                     || p.FullName.Contains(term)
                                     || p.PhoneNumber.Contains(term));
        }
        else
        {
            query = query.Where(p => p.FullName.Contains(term)
                                     || p.PhoneNumber.Contains(term));
        }

        return await query.OrderBy(p => p.FullName).ToListAsync();
    }

    public async Task<PatientRelations> GetRelationsAsync(int patientId)
    {
        var appointments = await Context.Appointments.CountAsync(a => a.PatientId == patientId);
        var admissions = await Context.Admissions.CountAsync(a => a.PatientId == patientId);
        var bills = await Context.Bills.CountAsync(b => b.PatientId == patientId);

        return new PatientRelations(appointments, admissions, bills);
    }

    public async Task<PatientSummaryDto?> GetSummaryAsync(int patientId)
    {
        if (!await Set.AsNoTracking().AnyAsync(p => p.PatientId == patientId))
        {
            return null;
        }

        var totalAppointments = await Context.Appointments.CountAsync(a => a.PatientId == patientId);
        var scheduledAppointments = await Context.Appointments.CountAsync(
            a => a.PatientId == patientId && a.Status == Appointment.StatusScheduled);

        var totalAdmissions = await Context.Admissions.CountAsync(a => a.PatientId == patientId);
        var activeAdm = await Context.Admissions.AsNoTracking()
            .Where(a => a.PatientId == patientId && a.DischargeDate == null)
            .Select(a => new { a.Ward, a.RoomNumber })
            .FirstOrDefaultAsync();

        var totalBills = await Context.Bills.CountAsync(b => b.PatientId == patientId);
        var totalBilled = await Context.Bills
            .Where(b => b.PatientId == patientId)
            .SumAsync(b => (decimal?)b.TotalAmount) ?? 0m;
        var totalPaid = await Context.Payments
            .Where(p => p.Bill.PatientId == patientId)
            .SumAsync(p => (decimal?)p.AmountPaid) ?? 0m;

        var recentAppointments = await Context.Appointments.AsNoTracking()
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.AppointmentDateTime)
            .Take(10)
            .Select(a => new PatientAppointmentDto(
                a.AppointmentId,
                a.AppointmentDateTime,
                a.Doctor.FullName,
                a.Status,
                a.Notes))
            .ToListAsync();

        var recentAdmissions = await Context.Admissions.AsNoTracking()
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.AdmissionDate)
            .Take(10)
            .Select(a => new PatientAdmissionDto(
                a.AdmissionId,
                a.AdmissionDate,
                a.DischargeDate,
                a.Ward,
                a.RoomNumber,
                a.DischargeDate == null ? "Active" : "Discharged"))
            .ToListAsync();

        var recentBills = await Context.Bills.AsNoTracking()
            .Where(b => b.PatientId == patientId)
            .OrderByDescending(b => b.BillDate)
            .Take(10)
            .Select(b => new PatientBillDto(
                b.BillId,
                b.BillDate,
                b.ServiceDescription,
                b.TotalAmount,
                b.Payments.Sum(p => p.AmountPaid),
                b.TotalAmount - b.Payments.Sum(p => p.AmountPaid),
                b.Status))
            .ToListAsync();

        return new PatientSummaryDto(
            patientId,
            totalAppointments,
            scheduledAppointments,
            totalAdmissions,
            activeAdm is not null,
            activeAdm is null ? null : $"{activeAdm.Ward} (Room {activeAdm.RoomNumber})",
            totalBills,
            totalBilled,
            totalPaid,
            totalBilled - totalPaid,
            recentAppointments,
            recentAdmissions,
            recentBills);
    }

    public async Task<IReadOnlyList<Patient>> FindPotentialDuplicatesAsync(
        string fullName, DateTime dateOfBirth, string phoneNumber, int excludePatientId = 0)
    {
        var normalizedName = fullName.Trim().ToLower();
        var normalizedPhone = phoneNumber.Trim();
        var dob = dateOfBirth.Date;

        return await Set.AsNoTracking()
            .Where(p => p.PatientId != excludePatientId
                        && (p.PhoneNumber == normalizedPhone
                            || (p.FullName.ToLower() == normalizedName && p.DateOfBirth == dob)))
            .OrderBy(p => p.FullName)
            .ToListAsync();
    }
}
