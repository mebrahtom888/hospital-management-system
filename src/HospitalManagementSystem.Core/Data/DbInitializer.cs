using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Data;

/// <summary>
/// Creates/updates the database schema and seeds synthetic test records
/// (users, departments, doctors, patients, appointments, admissions,
/// bills and payments). Seeding only runs when the Users table is empty.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(HmsDbContext db)
    {
        // Apply any pending EF Core migrations (creates the database if missing).
        await db.Database.MigrateAsync();

        if (await db.Users.AnyAsync())
        {
            return; // already seeded
        }

        var now = DateTime.Now;
        var today = DateTime.Today;

        // --- Users (passwords are hashed, never plaintext) -------------------
        db.Users.AddRange(
            new User
            {
                Username = "admin",
                PasswordHash = PasswordHasher.Hash("Admin@123"),
                FullName = "System Administrator",
                Role = User.RoleAdmin,
                IsActive = true,
                CreatedAt = now
            },
            new User
            {
                Username = "staff",
                PasswordHash = PasswordHasher.Hash("Staff@123"),
                FullName = "Reception Desk Staff",
                Role = User.RoleStaff,
                IsActive = true,
                CreatedAt = now
            });

        // --- Departments ------------------------------------------------------
        var departments = new[]
        {
            new Department { Name = "Pediatrics",       Description = "Infants, children and adolescents",   Location = "Block A, Floor 1" },
            new Department { Name = "Surgery",          Description = "General and specialized surgery",     Location = "Block B, Floor 2" },
            new Department { Name = "Laboratory",       Description = "Diagnostic laboratory and pathology",  Location = "Ground Floor, East Wing" },
            new Department { Name = "Cardiology",       Description = "Heart and cardiovascular care",        Location = "Block C, Floor 3" },
            new Department { Name = "General Medicine", Description = "General consultation and treatment",   Location = "Block A, Floor 2" }
        };
        db.Departments.AddRange(departments);

        // --- Doctors ----------------------------------------------------------
        var doctors = new[]
        {
            new Doctor { FullName = "Dr. Alice Mensah",  Specialization = "Pediatrics",      PhoneNumber = "0711000001", Email = "alice.mensah@hms.example",   Department = departments[0] },
            new Doctor { FullName = "Dr. Brian Okafor",  Specialization = "General Surgery", PhoneNumber = "0711000002", Email = "brian.okafor@hms.example",   Department = departments[1] },
            new Doctor { FullName = "Dr. Chika Dlamini", Specialization = "Pathology",       PhoneNumber = "0711000003", Email = "chika.dlamini@hms.example",  Department = departments[2] },
            new Doctor { FullName = "Dr. Daniel Kimani", Specialization = "Cardiology",      PhoneNumber = "0711000004", Email = "daniel.kimani@hms.example",  Department = departments[3] },
            new Doctor { FullName = "Dr. Esther Mwangi", Specialization = "General Practice",PhoneNumber = "0711000005", Email = "esther.mwangi@hms.example",  Department = departments[4] },
            new Doctor { FullName = "Dr. Farid Hassan",  Specialization = "Pediatrics",      PhoneNumber = "0711000006", Email = "farid.hassan@hms.example",   Department = departments[0] }
        };
        db.Doctors.AddRange(doctors);

        // --- Patients (synthetic data only) -----------------------------------
        var patients = new[]
        {
            new Patient { FullName = "John Banda",     Gender = Patient.GenderMale,   DateOfBirth = new DateTime(1990, 3, 14), Address = "12 Lake View Street",  PhoneNumber = "0722000001", RegistrationDate = now.AddDays(-120) },
            new Patient { FullName = "Mary Chirwa",    Gender = Patient.GenderFemale, DateOfBirth = new DateTime(1985, 7, 2),  Address = "44 Palm Avenue",       PhoneNumber = "0722000002", RegistrationDate = now.AddDays(-95) },
            new Patient { FullName = "Peter Zulu",     Gender = Patient.GenderMale,   DateOfBirth = new DateTime(2001, 1, 30), Address = "7 Market Road",        PhoneNumber = "0722000003", RegistrationDate = now.AddDays(-60) },
            new Patient { FullName = "Grace Nkosi",    Gender = Patient.GenderFemale, DateOfBirth = new DateTime(1978, 11, 22),Address = "90 Hillview Close",    PhoneNumber = "0722000004", RegistrationDate = now.AddDays(-45) },
            new Patient { FullName = "Samuel Adeyemi", Gender = Patient.GenderMale,   DateOfBirth = new DateTime(1996, 5, 9),  Address = "3 River Lane",         PhoneNumber = "0722000005", RegistrationDate = now.AddDays(-30) },
            new Patient { FullName = "Ruth Kamau",     Gender = Patient.GenderFemale, DateOfBirth = new DateTime(2015, 9, 18), Address = "21 Garden Street",     PhoneNumber = "0722000006", RegistrationDate = now.AddDays(-20) },
            new Patient { FullName = "David Moyo",     Gender = Patient.GenderMale,   DateOfBirth = new DateTime(1968, 12, 5), Address = "5 Industrial Area",    PhoneNumber = "0722000007", RegistrationDate = now.AddDays(-15) },
            new Patient { FullName = "Esther Phiri",   Gender = Patient.GenderFemale, DateOfBirth = new DateTime(1959, 4, 27), Address = "66 Central Avenue",    PhoneNumber = "0722000008", RegistrationDate = now.AddDays(-10) }
        };
        db.Patients.AddRange(patients);

        // --- Appointments (no doctor is double-booked within 30 minutes) ------
        var appointments = new[]
        {
            new Appointment { Patient = patients[0], Doctor = doctors[0], AppointmentDateTime = today.AddHours(9),                    Status = Appointment.StatusScheduled, Notes = "Routine check-up" },
            new Appointment { Patient = patients[5], Doctor = doctors[0], AppointmentDateTime = today.AddHours(9).AddMinutes(45),      Status = Appointment.StatusScheduled, Notes = "Vaccination follow-up" },
            new Appointment { Patient = patients[1], Doctor = doctors[1], AppointmentDateTime = today.AddHours(10),                   Status = Appointment.StatusScheduled, Notes = "Pre-surgery review" },
            new Appointment { Patient = patients[2], Doctor = doctors[2], AppointmentDateTime = today.AddDays(-1).AddHours(14),       Status = Appointment.StatusCompleted, Notes = "Blood tests" },
            new Appointment { Patient = patients[3], Doctor = doctors[3], AppointmentDateTime = today.AddDays(-1).AddHours(15),       Status = Appointment.StatusCancelled, Notes = "Patient rescheduled" },
            new Appointment { Patient = patients[4], Doctor = doctors[4], AppointmentDateTime = today.AddDays(1).AddHours(11),        Status = Appointment.StatusScheduled },
            new Appointment { Patient = patients[6], Doctor = doctors[5], AppointmentDateTime = today.AddDays(1).AddHours(11).AddMinutes(30), Status = Appointment.StatusScheduled, Notes = "Child asthma review" },
            new Appointment { Patient = patients[7], Doctor = doctors[3], AppointmentDateTime = today.AddDays(-2).AddHours(9),        Status = Appointment.StatusCompleted, Notes = "Heart scan review" }
        };
        db.Appointments.AddRange(appointments);

        // --- Admissions (one current, one discharged) -------------------------
        db.Admissions.AddRange(
            new Admission
            {
                Patient = patients[6],
                AdmissionDate = now.AddDays(-3),
                DischargeDate = null,                 // currently admitted
                Ward = "General Ward",
                RoomNumber = "G-12",
                Notes = "Observation after procedure"
            },
            new Admission
            {
                Patient = patients[7],
                AdmissionDate = now.AddDays(-10),
                DischargeDate = now.AddDays(-2),      // discharged
                Ward = "Private Ward",
                RoomNumber = "P-04",
                Notes = "Recovered and discharged"
            });

        // --- Bills and payments ----------------------------------------------
        var bill1 = new Bill
        {
            Patient = patients[6],
            ServiceDescription = "Ward charges and procedure (3 days)",
            TotalAmount = 450.50m,
            BillDate = now.AddDays(-1),
            Status = Bill.StatusPartial
        };
        var bill2 = new Bill
        {
            Patient = patients[7],
            ServiceDescription = "Laboratory tests and medication",
            TotalAmount = 1200.00m,
            BillDate = now.AddDays(-2),
            Status = Bill.StatusPaid
        };
        var bill3 = new Bill
        {
            Patient = patients[0],
            ServiceDescription = "Outpatient consultation",
            TotalAmount = 85.00m,
            BillDate = now,
            Status = Bill.StatusUnpaid
        };
        var bill4 = new Bill
        {
            Patient = patients[2],
            ServiceDescription = "Ultrasound scan",
            TotalAmount = 300.00m,
            BillDate = now.AddDays(-1),
            Status = Bill.StatusPaid
        };
        db.Bills.AddRange(bill1, bill2, bill3, bill4);

        db.Payments.AddRange(
            new Payment { Bill = bill1, AmountPaid = 200.00m,  PaymentDate = now.AddDays(-1), PaymentMethod = Payment.MethodCash,        ReferenceNumber = "RC-1001" },
            new Payment { Bill = bill2, AmountPaid = 1200.00m, PaymentDate = now.AddDays(-2), PaymentMethod = Payment.MethodCard,        ReferenceNumber = "CD-2002" },
            new Payment { Bill = bill4, AmountPaid = 300.00m,  PaymentDate = now.AddDays(-1), PaymentMethod = Payment.MethodBankTransfer, ReferenceNumber = "BT-3003" });

        await db.SaveChangesAsync();
    }
}
