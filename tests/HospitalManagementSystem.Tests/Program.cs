using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Tests;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

if (args.Contains("--unit", StringComparer.OrdinalIgnoreCase))
{
    return await OfflineUnitTests.RunAsync();
}

var failures = 0;
void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")}  {name}");
    if (!condition) failures++;
}

var options = new DbContextOptionsBuilder<HmsDbContext>()
    .UseSqlServer(AppConfig.ConnectionString)
    .Options;
using var db = new HmsDbContext(options);

// ================= A. Database creation and seeding =================
Console.WriteLine("\n--- A. Database + seed ---");
try
{
    await DbInitializer.InitializeAsync(db);
    Check("migrate + seed completed", true);
}
catch (Exception ex)
{
    Check("migrate + seed completed: " + ex.Message, false);
    return 1;
}

Check("2 users seeded", await db.Users.CountAsync() == 2);
Check("5 departments seeded", await db.Departments.CountAsync() == 5);
Check("6 doctors seeded", await db.Doctors.CountAsync() == 6);
Check("8 patients seeded", await db.Patients.CountAsync() == 8);
Check("8 appointments seeded", await db.Appointments.CountAsync() == 8);
Check("2 admissions seeded", await db.Admissions.CountAsync() == 2);
Check("1 current admission", await db.Admissions.CountAsync(a => a.DischargeDate == null) == 1);
Check("4 bills seeded", await db.Bills.CountAsync() == 4);
Check("3 payments seeded", await db.Payments.CountAsync() == 3);

var admin = await db.Users.FirstAsync(u => u.Username == "admin");
Check("stored password is hashed (not plaintext)", !admin.PasswordHash.Contains("Admin@123"));

// re-running the initializer must be safe (idempotent)
await DbInitializer.InitializeAsync(db);
Check("seeding is idempotent", await db.Patients.CountAsync() == 8);

// ================= B. Authentication =================
Console.WriteLine("\n--- B. Authentication ---");
var auth = new AuthService(db);

var adminLogin = await auth.LoginAsync("admin", "Admin@123");
Check("admin login succeeds", adminLogin.Success && adminLogin.Data!.Role == User.RoleAdmin);
Check("staff login succeeds", (await auth.LoginAsync("staff", "Staff@123")).Success);
Check("wrong password rejected", !await Success("admin", "wrong"));
Check("unknown user rejected", !await Success("nobody", "Admin@123"));
Check("empty credentials rejected", !await Success("", ""));

async Task<bool> Success(string u, string p) => (await auth.LoginAsync(u, p)).Success;

var staff = await db.Users.FirstAsync(u => u.Username == "staff");
staff.IsActive = false;
await db.SaveChangesAsync();
Check("disabled account rejected", !await Success("staff", "Staff@123"));
staff.IsActive = true;
await db.SaveChangesAsync();
Check("re-enabled account works again", await Success("staff", "Staff@123"));

// ---- password hashing: PBKDF2 compatibility (Wine-safe implementation) ----
static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
static byte[] Ascii(string s) => System.Text.Encoding.UTF8.GetBytes(s);

var saltBytes = Ascii("salt");
Check("PBKDF2-SHA256 vector c=1", Hex(PasswordHasher.DeriveKey("password", saltBytes, 1, 32))
      == "120fb6cffcf8b32c43e7225256c4f837a86548c92ccc35480805987cb70be17b");
Check("PBKDF2-SHA256 vector c=2", Hex(PasswordHasher.DeriveKey("password", saltBytes, 2, 32))
      == "ae4d0c95af6b46d32d0adff928f06dd02a303f8ef3c251dfd6e2d85a95474c43");
Check("PBKDF2-SHA256 vector c=4096", Hex(PasswordHasher.DeriveKey("password", saltBytes, 4096, 32))
      == "c5e478d59288c841aa530db6845c4c8d962893a001ce4e11a4963873aa98134a");

var randomSalt = RandomNumberGenerator.GetBytes(16);
var manualKey = PasswordHasher.DeriveKey("TestPass123", randomSalt, 1000, 32);
var platformKey = Rfc2898DeriveBytes.Pbkdf2("TestPass123", randomSalt, 1000, HashAlgorithmName.SHA256, 32);
Check("manual PBKDF2 matches platform implementation (32 bytes)", manualKey.SequenceEqual(platformKey));
var manualKey16 = PasswordHasher.DeriveKey("TestPass123", randomSalt, 1000, 16);
var platformKey16 = Rfc2898DeriveBytes.Pbkdf2("TestPass123", randomSalt, 1000, HashAlgorithmName.SHA256, 16);
Check("manual PBKDF2 matches platform implementation (16 bytes)", manualKey16.SequenceEqual(platformKey16));

var roundTripHash = PasswordHasher.Hash("RoundTrip1");
Check("hash/verify round trip", PasswordHasher.Verify("RoundTrip1", roundTripHash));
Check("wrong password fails verification", !PasswordHasher.Verify("RoundTrip2", roundTripHash));
Check("plaintext never stored", !roundTripHash.Contains("RoundTrip1"));
Check("tampered hash rejected gracefully",
      !PasswordHasher.Verify("RoundTrip1", "not-a-valid-hash")
      && !PasswordHasher.Verify("RoundTrip1", "abc.def.ghi"));

// Module tests (C-K) run with full rights; role rules are tested in section L.
var adminSeed = await db.Users.AsNoTracking().FirstAsync(u => u.Username == "admin");
SessionManager.Start(adminSeed);
Check("admin session active for module tests", SessionManager.IsAdmin);

// ================= C. Dashboard =================
Console.WriteLine("\n--- C. Dashboard ---");
var dash = new DashboardService(db);
var stats = await dash.GetStatsAsync();
Check("stats: 8 patients, 6 doctors, 8 appointments, 1 admission",
      stats == new DashboardStats(8, 6, 8, 1));

var recentAppointments = await dash.GetRecentAppointmentsAsync(5);
Check("recent appointments (5) with names", recentAppointments.Count == 5
      && recentAppointments.All(a => a.PatientName.Length > 0 && a.DoctorName.Length > 0));
Check("appointments sorted newest first",
      recentAppointments[0].AppointmentDateTime >= recentAppointments[^1].AppointmentDateTime);

var recentPayments = await dash.GetRecentPaymentsAsync(5);
Check("recent payments (3) with patient + service",
      recentPayments.Count == 3 && recentPayments.All(p => p.PatientName.Length > 0 && p.ServiceDescription.Length > 0));

// ================= D. Patient CRUD =================
Console.WriteLine("\n--- D. Patient management ---");
var patients = new PatientService(new PatientRepository(db));

Check("list all patients (8)", (await patients.GetAllAsync()).Count == 8);
Check("search by name", (await patients.SearchAsync("Mary")).Single().FullName == "Mary Chirwa");
Check("search by phone", (await patients.SearchAsync("0722000003")).Count == 1);
var firstId = (await patients.GetAllAsync())[0].PatientId;
Check("search by id", (await patients.SearchAsync(firstId.ToString())).Count >= 1);
Check("empty search returns all", (await patients.SearchAsync("")).Count == 8);
Check("no match returns empty", (await patients.SearchAsync("zzzznotfound")).Count == 0);

var newPatient = new Patient
{
    FullName = "Test Harness Patient",
    Gender = Patient.GenderMale,
    DateOfBirth = new DateTime(1995, 6, 15),
    Address = "1 Test Street",
    PhoneNumber = "0799000111"
};
var saved = await patients.SaveAsync(newPatient, isNew: true);
Check("insert patient", saved.Success && newPatient.PatientId > 0);
Check("registration date auto-set", newPatient.RegistrationDate != default);
Check("patient count now 9", (await patients.GetAllAsync()).Count == 9);

newPatient.PhoneNumber = "0799000222";
newPatient.Address = "2 Updated Street";
var updated = await patients.SaveAsync(newPatient, isNew: false);
Check("update patient", updated.Success);
var reloaded = await db.Patients.AsNoTracking().FirstAsync(p => p.PatientId == newPatient.PatientId);
Check("update persisted", reloaded.PhoneNumber == "0799000222" && reloaded.Address == "2 Updated Street");
Check("registration date preserved on update",
      reloaded.RegistrationDate == newPatient.RegistrationDate);

var invalid = await patients.SaveAsync(new Patient
{
    FullName = "", Gender = "Unknown", DateOfBirth = DateTime.Today,
    Address = "x", PhoneNumber = "12"
}, isNew: true);
Check("validation blocks bad input", !invalid.Success);

var deleted = await patients.DeleteAsync(newPatient.PatientId);
Check("delete patient without history", deleted.Success);
Check("count back to 8", (await patients.GetAllAsync()).Count == 8);

// patient WITH history must be protected
var withHistoryId = await db.Patients
    .Where(p => db.Appointments.Any(a => a.PatientId == p.PatientId))
    .Select(p => p.PatientId)
    .FirstAsync();
var guarded = await patients.DeleteAsync(withHistoryId);
Check("delete of patient with history refused", !guarded.Success
      && guarded.ErrorMessage.Contains("cannot be deleted"));
Check("guarded patient still exists", await db.Patients.AnyAsync(p => p.PatientId == withHistoryId));

// ================= E. Database constraints =================
Console.WriteLine("\n--- E. Database constraints ---");

db.Payments.Add(new Payment
{
    BillId = await db.Bills.Select(b => b.BillId).FirstAsync(),
    AmountPaid = -10m,
    PaymentDate = DateTime.Now,
    PaymentMethod = Payment.MethodCash
});
try
{
    await db.SaveChangesAsync();
    Check("CHECK constraint blocks negative payment", false);
}
catch (DbUpdateException)
{
    Check("CHECK constraint blocks negative payment", true);
    db.ChangeTracker.Clear();
}

db.Users.Add(new User { Username = "admin", PasswordHash = "x", FullName = "Duplicate", Role = User.RoleStaff });
try
{
    await db.SaveChangesAsync();
    Check("unique username enforced", false);
}
catch (DbUpdateException)
{
    Check("unique username enforced", true);
    db.ChangeTracker.Clear();
}

try
{
    var doctorWithAppointments = await db.Doctors
        .FirstAsync(d => db.Appointments.Any(a => a.DoctorId == d.DoctorId));
    db.Doctors.Remove(doctorWithAppointments);
    await db.SaveChangesAsync();
    Check("FK Restrict blocks deleting a doctor with appointments", false);
}
catch (DbUpdateException)
{
    Check("FK Restrict blocks deleting a doctor with appointments", true);
    db.ChangeTracker.Clear();
}

// ================= F. Doctor management =================
Console.WriteLine("\n--- F. Doctor management ---");
var doctors = new DoctorService(new DoctorRepository(db), new DepartmentRepository(db));

// Remove leftovers from a previous failed run so the suite starts at the seed state.
var leftoverTestDoctors = await db.Doctors
    .Where(d => d.FullName.StartsWith("Dr. Test") || d.FullName.StartsWith("Dr. Duplicate"))
    .ToListAsync();
if (leftoverTestDoctors.Count > 0)
{
    db.Doctors.RemoveRange(leftoverTestDoctors);
    await db.SaveChangesAsync();
}
Check("doctor baseline restored to 6", await db.Doctors.CountAsync() == 6);

var allDoctors = await doctors.GetAllAsync();
Check("list all doctors (6)", allDoctors.Count == 6);
Check("doctors carry department names", allDoctors.All(d => d.DepartmentName.Length > 0));
Check("doctors ordered by name",
      allDoctors.Select(d => d.FullName).SequenceEqual(allDoctors.Select(d => d.FullName).OrderBy(n => n)));

var departments = await doctors.GetDepartmentsAsync();
Check("department dropdown has 5 entries", departments.Count == 5);
Check("departments ordered by name",
      departments.Select(d => d.Name).SequenceEqual(departments.Select(d => d.Name).OrderBy(n => n)));

Check("search by name", (await doctors.SearchAsync("Alice")).Single().FullName == "Dr. Alice Mensah");
Check("search by specialization", (await doctors.SearchAsync("Cardiology")).Count >= 1);
Check("search by department name", (await doctors.SearchAsync("Surgery")).Count >= 1);
Check("search by phone", (await doctors.SearchAsync("0711000002")).Count == 1);
Check("search by e-mail", (await doctors.SearchAsync("brian.okafor@hms.example")).Count == 1);

var newDoctor = new Doctor
{
    FullName = "Dr. Test Harness",
    Specialization = "Neurology",
    PhoneNumber = "0711999888",
    Email = "test.harness@hms.example",
    DepartmentId = departments[0].DepartmentId
};
var added = await doctors.SaveAsync(newDoctor, isNew: true);
Check("insert doctor", added.Success && newDoctor.DoctorId > 0);
Check("doctor count now 7", (await doctors.GetAllAsync()).Count == 7);

var noEmail = await doctors.SaveAsync(new Doctor
{
    FullName = "Dr. Bad Email", Specialization = "X", PhoneNumber = "0711000009",
    Email = "not-an-email", DepartmentId = departments[0].DepartmentId
}, isNew: true);
Check("invalid e-mail rejected", !noEmail.Success && noEmail.ErrorMessage.Contains("e-mail"));

var noDepartment = await doctors.SaveAsync(new Doctor
{
    FullName = "Dr. No Dept", Specialization = "X", PhoneNumber = "0711000009",
    Email = "nodept@hms.example", DepartmentId = 0
}, isNew: true);
Check("missing department rejected", !noDepartment.Success && noDepartment.ErrorMessage.Contains("department"));

var duplicateEmail = await doctors.SaveAsync(new Doctor
{
    FullName = "Dr. Duplicate", Specialization = "X", PhoneNumber = "0711000009",
    Email = "alice.mensah@hms.example", DepartmentId = departments[0].DepartmentId
}, isNew: true);
Check("duplicate e-mail blocked cleanly before insert", !duplicateEmail.Success
      && duplicateEmail.ErrorMessage.Contains("already exists"));
db.ChangeTracker.Clear(); // the rejected entity must not stay queued for the next save

newDoctor.Specialization = "Neuroscience";
newDoctor.Email = "test.harness2@hms.example";
var doctorUpdated = await doctors.SaveAsync(newDoctor, isNew: false);
Check("update doctor", doctorUpdated.Success);
var reloadedDoctor = await db.Doctors.AsNoTracking().Include(d => d.Department)
    .FirstAsync(d => d.DoctorId == newDoctor.DoctorId);
Check("doctor update persisted",
      reloadedDoctor.Specialization == "Neuroscience"
      && reloadedDoctor.Email == "test.harness2@hms.example");

var doctorWithHistory = await db.Doctors
    .FirstAsync(d => db.Appointments.Any(a => a.DoctorId == d.DoctorId));
var guardedDoctor = await doctors.DeleteAsync(doctorWithHistory.DoctorId);
Check("doctor with appointments cannot be deleted", !guardedDoctor.Success
      && guardedDoctor.ErrorMessage.Contains("appointment history"));
Check("doctor still exists", await db.Doctors.AnyAsync(d => d.DoctorId == doctorWithHistory.DoctorId));

var removed = await doctors.DeleteAsync(newDoctor.DoctorId);
Check("doctor without appointments deleted", removed.Success);
Check("doctor count back to 6", (await doctors.GetAllAsync()).Count == 6);

// ================= G. Department management =================
Console.WriteLine("\n--- G. Department management ---");
var departments2 = new DepartmentService(new DepartmentRepository(db));

// Remove leftovers from a previous failed run so the suite starts at the seed state.
var leftoverDepts = await db.Departments
    .Where(d => d.Name.StartsWith("Test Dept") || d.Name.StartsWith("Radiology"))
    .ToListAsync();
if (leftoverDepts.Count > 0)
{
    db.Departments.RemoveRange(leftoverDepts);
    await db.SaveChangesAsync();
}
Check("department baseline restored to 5", await db.Departments.CountAsync() == 5);

var deptList = await departments2.GetAllAsync();
Check("list all departments (5)", deptList.Count == 5);
Check("departments ordered by name",
      deptList.Select(d => d.Name).SequenceEqual(deptList.Select(d => d.Name).OrderBy(n => n)));
Check("doctor counts populated (6 doctors total)", deptList.Sum(d => d.DoctorCount) == 6);
Check("Pediatrics has 2 doctors", deptList.Single(d => d.Name == "Pediatrics").DoctorCount == 2);

Check("search by name", (await departments2.SearchAsync("Surgery")).Single().Name == "Surgery");
Check("search by location", (await departments2.SearchAsync("Block C")).Single().Name == "Cardiology");
Check("case-insensitive search", (await departments2.SearchAsync("cardio")).Count == 1);
Check("empty search returns all", (await departments2.SearchAsync("")).Count == 5);
Check("no match returns empty", (await departments2.SearchAsync("zzznotfound")).Count == 0);

var newDept = new Department
{
    Name = "Test Dept Radiology",
    Location = "Block D, Floor 1",
    Description = "Diagnostic imaging"
};
var deptAdded = await departments2.SaveAsync(newDept, isNew: true);
Check("insert department", deptAdded.Success && newDept.DepartmentId > 0);
Check("department count now 6", (await departments2.GetAllAsync()).Count == 6);
Check("new department starts with 0 doctors",
      (await departments2.GetAllAsync()).Single(d => d.Name == "Test Dept Radiology").DoctorCount == 0);

var dupName = await departments2.SaveAsync(new Department { Name = "surgery" }, isNew: true);
Check("duplicate name rejected (case-insensitive, friendly message)",
      !dupName.Success && dupName.ErrorMessage.Contains("already exists"));

var blankName = await departments2.SaveAsync(new Department { Name = "   " }, isNew: true);
Check("blank name rejected", !blankName.Success && blankName.ErrorMessage.Contains("name is required"));

var longName = await departments2.SaveAsync(new Department { Name = new string('x', 101) }, isNew: true);
Check("name over 100 chars rejected", !longName.Success && longName.ErrorMessage.Contains("100 characters"));

newDept.Name = "Test Dept Radiology Renamed";
newDept.Location = "Block E, Floor 4";
var deptUpdated = await departments2.SaveAsync(newDept, isNew: false);
Check("update department", deptUpdated.Success);
var reloadedDept = await db.Departments.AsNoTracking().FirstAsync(d => d.DepartmentId == newDept.DepartmentId);
Check("department update persisted",
      reloadedDept.Name == "Test Dept Radiology Renamed" && reloadedDept.Location == "Block E, Floor 4");

var deptWithDoctors = await db.Departments.FirstAsync(d => d.Name == "Pediatrics");
var guardedDept = await departments2.DeleteAsync(deptWithDoctors.DepartmentId);
Check("department with doctors cannot be deleted", !guardedDept.Success
      && guardedDept.ErrorMessage.Contains("doctors are still assigned"));
Check("guarded department still exists",
      await db.Departments.AnyAsync(d => d.DepartmentId == deptWithDoctors.DepartmentId));

var deptNoDoctors = await db.Departments.FirstAsync(d => d.Name == "Test Dept Radiology Renamed");
var removedDept = await departments2.DeleteAsync(deptNoDoctors.DepartmentId);
Check("department without doctors deleted", removedDept.Success);
Check("department count back to 5", (await departments2.GetAllAsync()).Count == 5);

// Cross-module: a department used by the doctor form dropdown must still be complete
var dropdown = await new DoctorService(new DoctorRepository(db), new DepartmentRepository(db)).GetDepartmentsAsync();
Check("doctor dropdown still returns 5 departments ordered by name",
      dropdown.Count == 5
      && dropdown.Select(d => d.Name).SequenceEqual(dropdown.Select(d => d.Name).OrderBy(n => n)));

// ================= H. Appointments + 30-minute rule =================
Console.WriteLine("\n--- H. Appointments ---");
var appointments = new AppointmentService(
    new AppointmentRepository(db), new PatientRepository(db), new DoctorRepository(db));

// Remove leftovers from a previous failed run (tagged with a TESTH marker).
var leftoverAppts = await db.Appointments
    .Where(a => a.Notes != null && a.Notes.StartsWith("TESTH"))
    .ToListAsync();
if (leftoverAppts.Count > 0)
{
    db.Appointments.RemoveRange(leftoverAppts);
    await db.SaveChangesAsync();
}
Check("appointment baseline restored to 8", await db.Appointments.CountAsync() == 8);

var allAppts = await appointments.GetAllAsync();
Check("list all appointments (8)", allAppts.Count == 8);
Check("rows carry patient and doctor names", allAppts.All(a => a.PatientName.Length > 0 && a.DoctorName.Length > 0));
Check("ordered newest first",
      allAppts.Select(a => a.AppointmentDateTime).SequenceEqual(
          allAppts.Select(a => a.AppointmentDateTime).OrderByDescending(t => t)));

Check("search by patient name", (await appointments.SearchAsync("Mary")).Count == 1);
Check("search by doctor name", (await appointments.SearchAsync("Alice")).Count == 2);
Check("search by status", (await appointments.SearchAsync("Completed")).Count == 2);
Check("search by notes", (await appointments.SearchAsync("Vaccination")).Count == 1);
Check("empty search returns all", (await appointments.SearchAsync("")).Count == 8);
Check("no match returns empty", (await appointments.SearchAsync("zzznotfound")).Count == 0);

var patientOptions = await appointments.GetPatientsAsync();
var doctorOptions = await appointments.GetDoctorsAsync();
Check("patient dropdown: 8 ordered by name", patientOptions.Count == 8
      && patientOptions.Select(p => p.Name).SequenceEqual(patientOptions.Select(p => p.Name).OrderBy(n => n)));
Check("doctor dropdown: 6 ordered by name", doctorOptions.Count == 6);

int PatientId(string name) => db.Patients.First(p => p.FullName == name).PatientId;
int DoctorId(string name) => db.Doctors.First(d => d.FullName == name).DoctorId;
var today = DateTime.Today;

// ---- validation (no writes) ----
var v1 = await appointments.SaveAsync(new Appointment { PatientId = 0, DoctorId = 1, AppointmentDateTime = today.AddHours(12) }, true);
Check("no patient rejected", !v1.Success && v1.ErrorMessage.Contains("select a patient"));
var v2 = await appointments.SaveAsync(new Appointment { PatientId = 1, DoctorId = 0, AppointmentDateTime = today.AddHours(12) }, true);
Check("no doctor rejected", !v2.Success && v2.ErrorMessage.Contains("select a doctor"));
var v3 = await appointments.SaveAsync(new Appointment { PatientId = 1, DoctorId = 1, AppointmentDateTime = default }, true);
Check("missing date/time rejected", !v3.Success && v3.ErrorMessage.Contains("date and time are required"));
var v4 = await appointments.SaveAsync(new Appointment { PatientId = 1, DoctorId = 1, AppointmentDateTime = new DateTime(1800, 1, 1) }, true);
Check("year out of range rejected", !v4.Success && v4.ErrorMessage.Contains("between 1900 and 2100"));
var v5 = await appointments.SaveAsync(new Appointment { PatientId = 1, DoctorId = 1, AppointmentDateTime = today.AddHours(12), Notes = new string('n', 501) }, true);
Check("notes over 500 rejected", !v5.Success && v5.ErrorMessage.Contains("500 characters"));
var v6 = await appointments.SaveAsync(new Appointment { PatientId = 999999, DoctorId = 1, AppointmentDateTime = today.AddHours(12) }, true);
Check("unknown patient handled", !v6.Success && v6.ErrorMessage.Contains("patient no longer exists"));
var v7 = await appointments.SaveAsync(new Appointment { PatientId = 1, DoctorId = 999999, AppointmentDateTime = today.AddHours(12) }, true);
Check("unknown doctor handled", !v7.Success && v7.ErrorMessage.Contains("doctor no longer exists"));
Check("no appointments created by rejected saves", await db.Appointments.CountAsync() == 8);

// ---- the core 30-minute rule (seed slots are read from the DB so the
// suite stays valid on any run date, not just the day the DB was seeded) ----
var aliceDoctorId = DoctorId("Dr. Alice Mensah");
var aliceSlots = await db.Appointments.AsNoTracking()
    .Where(a => a.DoctorId == aliceDoctorId && a.Status == Appointment.StatusScheduled)
    .OrderBy(a => a.AppointmentDateTime)
    .Select(a => a.AppointmentDateTime)
    .ToListAsync();
Check("Alice has two seeded Scheduled slots", aliceSlots.Count == 2);
var aliceSlot = aliceSlots[0];

var alice = PatientId("John Banda"); // patient id reused only as a valid FK
var c1 = await appointments.SaveAsync(new Appointment
{
    PatientId = alice, DoctorId = aliceDoctorId,
    AppointmentDateTime = aliceSlot, Notes = "TESTH same slot"
}, true);
Check("same time blocked", !c1.Success && c1.ErrorMessage.Contains("30 minutes"));

var c2 = await appointments.SaveAsync(new Appointment
{
    PatientId = alice, DoctorId = aliceDoctorId,
    AppointmentDateTime = aliceSlot.AddMinutes(15), Notes = "TESTH inside window"
}, true);
Check("inside 30-min window blocked", !c2.Success && c2.ErrorMessage.Contains("Scheduled appointment already exists"));

var c3 = await appointments.SaveAsync(new Appointment
{
    PatientId = alice, DoctorId = aliceDoctorId,
    AppointmentDateTime = aliceSlot.AddMinutes(29), Notes = "TESTH 29 min"
}, true);
Check("29 minutes blocked", !c3.Success);

// Exactly 30 minutes apart is allowed (uses Farid's seeded Scheduled slot).
var faridDoctorId = DoctorId("Dr. Farid Hassan");
var faridSlot = await db.Appointments.AsNoTracking()
    .Where(a => a.DoctorId == faridDoctorId && a.Status == Appointment.StatusScheduled)
    .Select(a => a.AppointmentDateTime)
    .FirstAsync();

var boundary = new Appointment
{
    PatientId = alice, DoctorId = faridDoctorId,
    AppointmentDateTime = faridSlot.AddMinutes(30), Notes = "TESTH boundary 30 min"
};
var c4 = await appointments.SaveAsync(boundary, true);
Check("exactly 30 minutes ALLOWED (back-to-back)", c4.Success && boundary.AppointmentId > 0);

var c5 = await appointments.SaveAsync(new Appointment
{
    PatientId = alice, DoctorId = faridDoctorId,
    AppointmentDateTime = faridSlot.AddMinutes(29), Notes = "TESTH 29 min farid"
}, true);
Check("29 minutes from a seeded slot blocked", !c5.Success);

// Cancelled/Completed appointments never block (Daniel's seeded cancelled slot).
var danielDoctorId = DoctorId("Dr. Daniel Kimani");
var danielCancelled = await db.Appointments.AsNoTracking()
    .FirstAsync(a => a.DoctorId == danielDoctorId
                     && a.Status == Appointment.StatusCancelled);

var freeByStatus = new Appointment
{
    PatientId = alice, DoctorId = danielCancelled.DoctorId,
    AppointmentDateTime = danielCancelled.AppointmentDateTime,
    Notes = "TESTH over cancelled"
};
var c6 = await appointments.SaveAsync(freeByStatus, true);
Check("Cancelled slot does not block", c6.Success);

// Finds a start time not within 30 minutes of any Scheduled slot of a doctor.
async Task<DateTime> FindFreeSlotAsync(int doctorId, DateTime start)
{
    var taken = await db.Appointments.AsNoTracking()
        .Where(a => a.DoctorId == doctorId && a.Status == Appointment.StatusScheduled)
        .Select(a => a.AppointmentDateTime)
        .ToListAsync();

    var candidate = start;
    while (taken.Any(t => Math.Abs((t - candidate).TotalMinutes) < 30))
    {
        candidate = candidate.AddMinutes(30);
    }

    return candidate;
}

// Same time as Alice's slot for a different doctor is allowed.
var estherSlot = await FindFreeSlotAsync(DoctorId("Dr. Esther Mwangi"), aliceSlot);
var otherDoctor = new Appointment
{
    PatientId = alice, DoctorId = DoctorId("Dr. Esther Mwangi"),
    AppointmentDateTime = estherSlot, Notes = "TESTH other doctor"
};
var c7 = await appointments.SaveAsync(otherDoctor, true);
Check("same time allowed for a different doctor", c7.Success);

// A free slot for the edit/status tests.
var brianDoctorId = DoctorId("Dr. Brian Okafor");
var editableSlot = await FindFreeSlotAsync(brianDoctorId, aliceSlot.AddHours(6));
var editable = new Appointment
{
    PatientId = PatientId("Mary Chirwa"), DoctorId = brianDoctorId,
    AppointmentDateTime = editableSlot, Notes = "TESTH editable"
};
var c8 = await appointments.SaveAsync(editable, true);
Check("free slot accepted", c8.Success && editable.AppointmentId > 0);
Check("new appointments are always Scheduled", editable.Status == Appointment.StatusScheduled);
Check("12 appointments now", await db.Appointments.CountAsync() == 12);

// ---- reschedule enforces the rule too ----
var clashMove = editable;
clashMove.DoctorId = aliceDoctorId;
clashMove.AppointmentDateTime = aliceSlot.AddMinutes(10);
var m1 = await appointments.SaveAsync(clashMove, isNew: false);
Check("reschedule into a conflict blocked", !m1.Success && m1.ErrorMessage.Contains("30 minutes"));

var movedSlot = await FindFreeSlotAsync(brianDoctorId, editableSlot.AddHours(3));
editable.DoctorId = brianDoctorId;
editable.AppointmentDateTime = movedSlot;
var m2 = await appointments.SaveAsync(editable, isNew: false);
Check("reschedule to a free slot allowed", m2.Success);
var moved = await db.Appointments.AsNoTracking().FirstAsync(a => a.AppointmentId == editable.AppointmentId);
Check("reschedule persisted", moved.AppointmentDateTime == movedSlot);

// ---- status transitions ----
var doneAppt = await db.Appointments.FirstAsync(a => a.Status == Appointment.StatusCompleted);
var s0 = await appointments.ChangeStatusAsync(doneAppt.AppointmentId, "Bogus");
Check("invalid target status rejected", !s0.Success && s0.ErrorMessage.Contains("Completed or Cancelled"));

var s1 = await appointments.ChangeStatusAsync(editable.AppointmentId, Appointment.StatusCompleted);
Check("Scheduled -> Completed allowed", s1.Success);
Check("status persisted", (await db.Appointments.AsNoTracking().FirstAsync(a => a.AppointmentId == editable.AppointmentId)).Status == "Completed");

var s2 = await appointments.ChangeStatusAsync(editable.AppointmentId, Appointment.StatusCancelled);
Check("Completed -> Cancelled rejected", !s2.Success && s2.ErrorMessage.Contains("already Completed"));

var cancelledSeed = await db.Appointments.FirstAsync(a => a.Status == Appointment.StatusCancelled);
var s3 = await appointments.ChangeStatusAsync(cancelledSeed.AppointmentId, Appointment.StatusCompleted);
Check("Cancelled -> Completed rejected", !s3.Success);

var s4 = await appointments.ChangeStatusAsync(boundary.AppointmentId, Appointment.StatusCancelled);
Check("second appointment cancelled", s4.Success);

// Completed appointments become read-only.
var readOnly = editable;
readOnly.Notes = "attempting an edit";
var e1 = await appointments.SaveAsync(readOnly, isNew: false);
Check("editing a Completed appointment rejected", !e1.Success && e1.ErrorMessage.Contains("Only Scheduled"));

// ---- cleanup: every TESTH appointment must disappear ----
db.ChangeTracker.Clear();
var tagged = await db.Appointments
    .Where(a => a.Notes != null && a.Notes.StartsWith("TESTH"))
    .ToListAsync();
db.Appointments.RemoveRange(tagged);
await db.SaveChangesAsync();
Check("4 test appointments cleaned up", tagged.Count == 4);
Check("appointments back to seed count (8)", await db.Appointments.CountAsync() == 8);
var aliceId = DoctorId("Dr. Alice Mensah");
Check("seed appointments untouched (Alice still 9:00 + 9:45)",
      await db.Appointments.CountAsync(a => a.DoctorId == aliceId) == 2);

// ================= I. Admissions =================
Console.WriteLine("\n--- I. Admissions ---");
var admissions = new AdmissionService(new AdmissionRepository(db), new PatientRepository(db));

// Remove leftovers from a previous failed run (tagged with a TESTI marker).
var leftoverAdm = await db.Admissions
    .Where(a => a.Notes != null && a.Notes.StartsWith("TESTI"))
    .ToListAsync();
if (leftoverAdm.Count > 0)
{
    db.Admissions.RemoveRange(leftoverAdm);
    await db.SaveChangesAsync();
}
Check("admission baseline restored to 2", await db.Admissions.CountAsync() == 2);

var allAdm = await admissions.GetAllAsync();
Check("list all admissions (2)", allAdm.Count == 2);
Check("rows carry patient names", allAdm.All(a => a.PatientName.Length > 0));
Check("active status computed (1 active, 1 discharged)",
      allAdm.Count(a => a.IsActive) == 1 && allAdm.Count(a => !a.IsActive) == 1);
Check("ordered newest first",
      allAdm.Select(a => a.AdmissionDate).SequenceEqual(
          allAdm.Select(a => a.AdmissionDate).OrderByDescending(t => t)));

Check("search by patient", (await admissions.SearchAsync("David")).Count == 1);
Check("search by ward", (await admissions.SearchAsync("General Ward")).Count == 1);
Check("search by room", (await admissions.SearchAsync("G-12")).Count == 1);
Check("search by status Active", (await admissions.SearchAsync("Active")).Count == 1);
Check("search by status Discharged", (await admissions.SearchAsync("Discharged")).Count == 1);
Check("empty search returns all", (await admissions.SearchAsync("")).Count == 2);
Check("no match returns empty", (await admissions.SearchAsync("zzznotfound")).Count == 0);

var admPatients = await admissions.GetPatientsAsync();
Check("patient dropdown: 8 ordered by name", admPatients.Count == 8
      && admPatients.Select(p => p.Name).SequenceEqual(admPatients.Select(p => p.Name).OrderBy(n => n)));

// ---- validation (no writes) ----
int JohnId = db.Patients.First(p => p.FullName == "John Banda").PatientId;
int DavidId = db.Patients.First(p => p.FullName == "David Moyo").PatientId;
int EstherId = db.Patients.First(p => p.FullName == "Esther Phiri").PatientId;
var admNow = DateTime.Now;

var a1 = await admissions.SaveAsync(new Admission { PatientId = 0, AdmissionDate = admNow, Ward = "W", RoomNumber = "R" }, true);
Check("no patient rejected", !a1.Success && a1.ErrorMessage.Contains("select a patient"));
var a2 = await admissions.SaveAsync(new Admission { PatientId = JohnId, AdmissionDate = default, Ward = "W", RoomNumber = "R" }, true);
Check("missing admission date rejected", !a2.Success && a2.ErrorMessage.Contains("Admission date is required"));
var a3 = await admissions.SaveAsync(new Admission { PatientId = JohnId, AdmissionDate = new DateTime(1800, 1, 1), Ward = "W", RoomNumber = "R" }, true);
Check("year out of range rejected", !a3.Success && a3.ErrorMessage.Contains("between 1900 and 2100"));
var a4 = await admissions.SaveAsync(new Admission { PatientId = JohnId, AdmissionDate = admNow, Ward = "  ", RoomNumber = "R" }, true);
Check("missing ward rejected", !a4.Success && a4.ErrorMessage.Contains("Ward is required"));
var a5 = await admissions.SaveAsync(new Admission { PatientId = JohnId, AdmissionDate = admNow, Ward = new string('w', 51), RoomNumber = "R" }, true);
Check("ward over 50 rejected", !a5.Success && a5.ErrorMessage.Contains("50 characters"));
var a6 = await admissions.SaveAsync(new Admission { PatientId = JohnId, AdmissionDate = admNow, Ward = "W", RoomNumber = "" }, true);
Check("missing room rejected", !a6.Success && a6.ErrorMessage.Contains("Room number is required"));
var a7 = await admissions.SaveAsync(new Admission { PatientId = JohnId, AdmissionDate = admNow, Ward = "W", RoomNumber = new string('r', 21) }, true);
Check("room over 20 rejected", !a7.Success && a7.ErrorMessage.Contains("20 characters"));
var a8 = await admissions.SaveAsync(new Admission { PatientId = JohnId, AdmissionDate = admNow, Ward = "W", RoomNumber = "R", Notes = new string('n', 501) }, true);
Check("notes over 500 rejected", !a8.Success && a8.ErrorMessage.Contains("500 characters"));
var a9 = await admissions.SaveAsync(new Admission { PatientId = 999999, AdmissionDate = admNow, Ward = "W", RoomNumber = "R" }, true);
Check("unknown patient handled", !a9.Success && a9.ErrorMessage.Contains("patient no longer exists"));
Check("no admissions created by rejected saves", await db.Admissions.CountAsync() == 2);

// ---- admit ----
var newAdm = new Admission
{
    PatientId = JohnId,
    AdmissionDate = admNow,
    Ward = "Test Ward",
    RoomNumber = "T-01",
    Notes = "TESTI first admission"
};
var admit1 = await admissions.SaveAsync(newAdm, isNew: true);
Check("admit patient", admit1.Success && newAdm.AdmissionId > 0);
Check("new admission is active", newAdm.DischargeDate is null);
Check("admission count now 3", await db.Admissions.CountAsync() == 3);

var admit2 = await admissions.SaveAsync(new Admission
{
    PatientId = JohnId, AdmissionDate = admNow, Ward = "Other", RoomNumber = "T-02"
}, true);
Check("same patient cannot be admitted twice", !admit2.Success
      && admit2.ErrorMessage.Contains("already admitted"));

var admit3 = await admissions.SaveAsync(new Admission
{
    PatientId = DavidId, AdmissionDate = admNow, Ward = "Other", RoomNumber = "T-03"
}, true);
Check("patient with active admission refused (with details)", !admit3.Success
      && admit3.ErrorMessage.Contains("G-12"));
Check("still only 3 admissions", await db.Admissions.CountAsync() == 3);

// ---- edit active admission ----
var johnAdmId = newAdm.AdmissionId;
var edit1 = await admissions.SaveAsync(new Admission
{
    AdmissionId = johnAdmId, PatientId = JohnId, AdmissionDate = admNow,
    DischargeDate = null, Ward = "Test Ward B", RoomNumber = "T-07",
    Notes = "TESTI edited"
}, isNew: false);
Check("edit active admission", edit1.Success);
var edited = await db.Admissions.AsNoTracking().FirstAsync(a => a.AdmissionId == johnAdmId);
Check("edit persisted", edited.Ward == "Test Ward B" && edited.RoomNumber == "T-07");
Check("edit kept admission active", edited.DischargeDate is null);

var changePatient = await admissions.SaveAsync(new Admission
{
    AdmissionId = johnAdmId, PatientId = DavidId, AdmissionDate = admNow,
    Ward = "Test Ward B", RoomNumber = "T-07"
}, isNew: false);
Check("cannot assign a patient who is already admitted", !changePatient.Success
      && changePatient.ErrorMessage.Contains("active admission"));

// ---- discharge ----
var d1 = await admissions.DischargeAsync(999999, DateTime.Today);
Check("discharge of missing admission handled", !d1.Success && d1.ErrorMessage.Contains("no longer exists"));

var estherAdm = await db.Admissions.FirstAsync(a => a.PatientId == EstherId);
var d2 = await admissions.DischargeAsync(estherAdm.AdmissionId, DateTime.Today);
Check("already-discharged admission refused", !d2.Success && d2.ErrorMessage.Contains("already discharged"));

var d3 = await admissions.DischargeAsync(johnAdmId, admNow.Date.AddDays(-5));
Check("discharge before admission date refused", !d3.Success
      && d3.ErrorMessage.Contains("cannot be before"));

var d4 = await admissions.DischargeAsync(johnAdmId, DateTime.Today);
Check("same-day discharge allowed (CHECK constraint held)", d4.Success);
var discharged = await db.Admissions.AsNoTracking().FirstAsync(a => a.AdmissionId == johnAdmId);
Check("discharge date persisted", discharged.DischargeDate is not null && !discharged.IsActive);

var d5 = await admissions.DischargeAsync(johnAdmId, DateTime.Today);
Check("second discharge refused", !d5.Success && d5.ErrorMessage.Contains("already discharged"));

// ---- discharged admissions are read-only ----
// (the form always sends DischargeDate = null, like the UI does)
var editDischarged = await admissions.SaveAsync(new Admission
{
    AdmissionId = johnAdmId, PatientId = JohnId, AdmissionDate = admNow,
    DischargeDate = null, Ward = "Changed", RoomNumber = "X"
}, isNew: false);
Check("editing a discharged admission rejected", !editDischarged.Success
      && editDischarged.ErrorMessage.Contains("historical"));

var editWithDischarge = await admissions.SaveAsync(new Admission
{
    AdmissionId = johnAdmId, PatientId = JohnId, AdmissionDate = admNow,
    DischargeDate = discharged.DischargeDate, Ward = "Changed", RoomNumber = "X"
}, isNew: false);
Check("setting DischargeDate through Save is refused", !editWithDischarge.Success
      && editWithDischarge.ErrorMessage.Contains("Discharge action"));

// ---- cleanup ----
db.ChangeTracker.Clear();
var taggedAdm = await db.Admissions
    .Where(a => a.Notes != null && a.Notes.StartsWith("TESTI"))
    .ToListAsync();
db.Admissions.RemoveRange(taggedAdm);
await db.SaveChangesAsync();
Check("1 test admission cleaned up", taggedAdm.Count == 1);
Check("admissions back to seed count (2)", await db.Admissions.CountAsync() == 2);
Check("seed active admission untouched (David Moyo)",
      await db.Admissions.CountAsync(a => a.DischargeDate == null) == 1);

var finalStats = await new DashboardService(db).GetStatsAsync();
Check("dashboard still reports 1 current admission", finalStats.CurrentAdmissions == 1);

// ================= J. Billing & payments =================
Console.WriteLine("\n--- J. Billing & payments ---");
var bills2 = new BillService(new BillRepository(db), new PaymentRepository(db), new PatientRepository(db));

// Remove leftovers from a previous failed run (bills tagged TESTJ; their
// payments must go first because of the Restrict foreign key).
db.ChangeTracker.Clear();
var leftoverBills = await db.Bills
    .Where(b => b.ServiceDescription.StartsWith("TESTJ"))
    .Select(b => b.BillId)
    .ToListAsync();
if (leftoverBills.Count > 0)
{
    var leftoverPays = await db.Payments.Where(p => leftoverBills.Contains(p.BillId)).ToListAsync();
    db.Payments.RemoveRange(leftoverPays);
    var billEntities = await db.Bills.Where(b => leftoverBills.Contains(b.BillId)).ToListAsync();
    db.Bills.RemoveRange(billEntities);
    await db.SaveChangesAsync();
}
Check("bill baseline restored (4 bills, 3 payments)",
      await db.Bills.CountAsync() == 4 && await db.Payments.CountAsync() == 3);

// ---- derived values on seed data ----
var billList = await bills2.GetAllAsync();
Check("list all bills (4)", billList.Count == 4);
Check("paid/balance computed for the Partial bill",
      billList.Single(b => b.Status == Bill.StatusPartial) is { TotalAmount: 450.50m, PaidAmount: 200.00m, OutstandingBalance: 250.50m });
Check("bill without payments shows zero paid",
      billList.Single(b => b.Status == Bill.StatusUnpaid) is { PaidAmount: 0m, OutstandingBalance: 85.00m });
Check("fully paid bills show zero balance",
      billList.Where(b => b.Status == Bill.StatusPaid).All(b => b.PaidAmount == b.TotalAmount && b.OutstandingBalance == 0m));
Check("status matches payments for every seed bill",
      billList.All(b => BillService.ComputeStatus(b.TotalAmount, b.PaidAmount) == b.Status));
Check("rows carry patient names", billList.All(b => b.PatientName.Length > 0));
Check("ordered newest first",
      billList.Select(b => b.BillDate).SequenceEqual(billList.Select(b => b.BillDate).OrderByDescending(t => t)));

Check("search by patient", (await bills2.SearchAsync("David")).Count == 1);
Check("search by description", (await bills2.SearchAsync("Ultrasound")).Count == 1);
Check("search by status", (await bills2.SearchAsync("Unpaid")).Count == 1);
Check("empty search returns all", (await bills2.SearchAsync("")).Count == 4);
Check("no match returns empty", (await bills2.SearchAsync("zzznotfound")).Count == 0);

var billPatients = await bills2.GetPatientsAsync();
Check("patient dropdown: 8 ordered by name", billPatients.Count == 8
      && billPatients.Select(p => p.Name).SequenceEqual(billPatients.Select(p => p.Name).OrderBy(n => n)));

// ---- status derivation (pure function) ----
Check("compute: unpaid", BillService.ComputeStatus(100m, 0m) == Bill.StatusUnpaid);
Check("compute: partial", BillService.ComputeStatus(100m, 40m) == Bill.StatusPartial);
Check("compute: paid exactly", BillService.ComputeStatus(100m, 100m) == Bill.StatusPaid);
Check("compute: overpaid edge stays Paid", BillService.ComputeStatus(100m, 150m) == Bill.StatusPaid);

// ---- validation (no writes) ----
int JohnBillId = db.Patients.First(p => p.FullName == "John Banda").PatientId;
var b1 = await bills2.SaveAsync(new Bill { PatientId = 0, ServiceDescription = "X", TotalAmount = 10m, BillDate = DateTime.Today }, true);
Check("no patient rejected", !b1.Success && b1.ErrorMessage.Contains("select a patient"));
var b2 = await bills2.SaveAsync(new Bill { PatientId = JohnBillId, ServiceDescription = "  ", TotalAmount = 10m, BillDate = DateTime.Today }, true);
Check("blank description rejected", !b2.Success && b2.ErrorMessage.Contains("Service description is required"));
var b3 = await bills2.SaveAsync(new Bill { PatientId = JohnBillId, ServiceDescription = new string('s', 251), TotalAmount = 10m, BillDate = DateTime.Today }, true);
Check("description over 250 rejected", !b3.Success && b3.ErrorMessage.Contains("250 characters"));
var b4 = await bills2.SaveAsync(new Bill { PatientId = JohnBillId, ServiceDescription = "X", TotalAmount = 0m, BillDate = DateTime.Today }, true);
Check("zero total rejected", !b4.Success && b4.ErrorMessage.Contains("greater than 0"));
var b5 = await bills2.SaveAsync(new Bill { PatientId = JohnBillId, ServiceDescription = "X", TotalAmount = -5m, BillDate = DateTime.Today }, true);
Check("negative total rejected", !b5.Success && b5.ErrorMessage.Contains("greater than 0"));
var b6 = await bills2.SaveAsync(new Bill { PatientId = JohnBillId, ServiceDescription = "X", TotalAmount = 10m, BillDate = new DateTime(1800, 1, 1) }, true);
Check("bill year out of range rejected", !b6.Success && b6.ErrorMessage.Contains("Bill date must be between"));
var b7 = await bills2.SaveAsync(new Bill { PatientId = 999999, ServiceDescription = "X", TotalAmount = 10m, BillDate = DateTime.Today }, true);
Check("unknown patient handled", !b7.Success && b7.ErrorMessage.Contains("patient no longer exists"));
Check("no bills created by rejected saves", await db.Bills.CountAsync() == 4);

// ---- create bill ----
var newBill = new Bill
{
    PatientId = JohnBillId,
    ServiceDescription = "TESTJ consultation",
    TotalAmount = 100.00m,
    BillDate = DateTime.Today
};
var created = await bills2.SaveAsync(newBill, isNew: true);
Check("create bill", created.Success && newBill.BillId > 0);
Check("new bill is Unpaid", newBill.Status == Bill.StatusUnpaid);
Check("bill count now 5", await db.Bills.CountAsync() == 5);
Check("new bill has no payments", (await bills2.GetPaymentsAsync(newBill.BillId)).Count == 0);

// ---- payment validation ----
var p1 = await bills2.AddPaymentAsync(new Payment { BillId = newBill.BillId, AmountPaid = 0m, PaymentDate = DateTime.Today, PaymentMethod = Payment.MethodCash });
Check("zero payment rejected", !p1.Success && p1.ErrorMessage.Contains("greater than 0"));
var p2 = await bills2.AddPaymentAsync(new Payment { BillId = newBill.BillId, AmountPaid = -50m, PaymentDate = DateTime.Today, PaymentMethod = Payment.MethodCash });
Check("negative payment rejected", !p2.Success && p2.ErrorMessage.Contains("greater than 0"));
var p3 = await bills2.AddPaymentAsync(new Payment { BillId = newBill.BillId, AmountPaid = 10m, PaymentDate = DateTime.Today, PaymentMethod = "Cheque" });
Check("invalid method rejected", !p3.Success && p3.ErrorMessage.Contains("Cash, Card or BankTransfer"));
var p4 = await bills2.AddPaymentAsync(new Payment { BillId = newBill.BillId, AmountPaid = 10m, PaymentDate = DateTime.Today, PaymentMethod = Payment.MethodCash, ReferenceNumber = new string('r', 51) });
Check("reference over 50 rejected", !p4.Success && p4.ErrorMessage.Contains("50 characters"));
var p5 = await bills2.AddPaymentAsync(new Payment { BillId = newBill.BillId, AmountPaid = 10m, PaymentDate = new DateTime(1800, 1, 1), PaymentMethod = Payment.MethodCash });
Check("payment year out of range rejected", !p5.Success && p5.ErrorMessage.Contains("Payment date must be between"));
var p6 = await bills2.AddPaymentAsync(new Payment { BillId = 999999, AmountPaid = 10m, PaymentDate = DateTime.Today, PaymentMethod = Payment.MethodCash });
Check("payment on missing bill handled", !p6.Success && p6.ErrorMessage.Contains("This bill no longer exists"));
Check("rejected payments were not stored", await db.Payments.CountAsync() == 3);

// ---- payments drive the status ----
var pay60 = new Payment { BillId = newBill.BillId, AmountPaid = 60.00m, PaymentDate = DateTime.Today, PaymentMethod = Payment.MethodCash, ReferenceNumber = "TESTJ-R1" };
var p7 = await bills2.AddPaymentAsync(pay60);
Check("partial payment recorded", p7.Success && pay60.PaymentId > 0);
var after60 = (await bills2.GetAllAsync()).Single(b => b.BillId == newBill.BillId);
Check("status -> Partial, balance 40", after60.Status == Bill.StatusPartial
      && after60.PaidAmount == 60.00m && after60.OutstandingBalance == 40.00m);

var pay40 = new Payment { BillId = newBill.BillId, AmountPaid = 40.00m, PaymentDate = DateTime.Today, PaymentMethod = Payment.MethodCard };
var p8 = await bills2.AddPaymentAsync(pay40);
Check("final payment recorded", p8.Success);
var after40 = (await bills2.GetAllAsync()).Single(b => b.BillId == newBill.BillId);
Check("status -> Paid, balance 0", after40.Status == Bill.StatusPaid
      && after40.PaidAmount == 100.00m && after40.OutstandingBalance == 0m);

var p9 = await bills2.AddPaymentAsync(new Payment { BillId = newBill.BillId, AmountPaid = 1m, PaymentDate = DateTime.Today, PaymentMethod = Payment.MethodCash });
Check("overpayment refused with balance", !p9.Success && p9.ErrorMessage.Contains("outstanding balance"));

var billPayments = await bills2.GetPaymentsAsync(newBill.BillId);
Check("payments listed (2), newest first", billPayments.Count == 2
      && billPayments[0].AmountPaid == 40.00m && billPayments[1].AmountPaid == 60.00m);

// ---- editing a paid bill ----
var paid100 = await bills2.GetAllAsync();
var johnSeedBill = paid100.Single(b => b.ServiceDescription == "TESTJ consultation");
var billEdit1 = await bills2.SaveAsync(new Bill
{
    BillId = johnSeedBill.BillId, PatientId = JohnBillId,
    ServiceDescription = "TESTJ consultation", TotalAmount = 90.00m,
    BillDate = DateTime.Today
}, isNew: false);
Check("total below amount paid refused", !billEdit1.Success && billEdit1.ErrorMessage.Contains("already paid"));

var billEdit2 = await bills2.SaveAsync(new Bill
{
    BillId = johnSeedBill.BillId, PatientId = JohnBillId,
    ServiceDescription = "TESTJ consultation (extended)", TotalAmount = 150.00m,
    BillDate = DateTime.Today
}, isNew: false);
Check("raising the total allowed", billEdit2.Success);
var afterRaise = (await bills2.GetAllAsync()).Single(b => b.BillId == johnSeedBill.BillId);
Check("status recomputed after total change (Paid -> Partial)",
      afterRaise.Status == Bill.StatusPartial && afterRaise.OutstandingBalance == 50.00m);

// ---- delete guards ----
var seedPartial = (await bills2.GetAllAsync()).Single(b => b.Status == Bill.StatusPartial && b.ServiceDescription.StartsWith("Ward"));
var del1 = await bills2.DeleteAsync(seedPartial.BillId);
Check("bill with payments cannot be deleted", !del1.Success && del1.ErrorMessage.Contains("payment history"));
Check("guarded bill still exists", await db.Bills.AnyAsync(b => b.BillId == seedPartial.BillId));

var del2 = await bills2.DeleteAsync(999999);
Check("delete of missing bill handled", !del2.Success && del2.ErrorMessage.Contains("no longer exists"));

var disposable = new Bill
{
    PatientId = JohnBillId, ServiceDescription = "TESTJ delete me",
    TotalAmount = 50m, BillDate = DateTime.Today
};
Check("create disposable bill", (await bills2.SaveAsync(disposable, isNew: true)).Success);
Check("bill without payments can be deleted", (await bills2.DeleteAsync(disposable.BillId)).Success);

// ---- cleanup ----
db.ChangeTracker.Clear();
var taggedBills = await db.Bills.Where(b => b.ServiceDescription.StartsWith("TESTJ")).Select(b => b.BillId).ToListAsync();
var taggedPayments = await db.Payments.Where(p => taggedBills.Contains(p.BillId)).ToListAsync();
db.Payments.RemoveRange(taggedPayments);
var taggedBillRows = await db.Bills.Where(b => taggedBills.Contains(b.BillId)).ToListAsync();
db.Bills.RemoveRange(taggedBillRows);
await db.SaveChangesAsync();
Check("cleanup removed 1 bill and 2 payments", taggedBills.Count == 1 && taggedPayments.Count == 2);
Check("billing back to seed (4 bills, 3 payments)",
      await db.Bills.CountAsync() == 4 && await db.Payments.CountAsync() == 3);

var recentPays = await new DashboardService(db).GetRecentPaymentsAsync(10);
Check("dashboard recent payments still 3", recentPays.Count == 3);

// ================= K. Reports =================
Console.WriteLine("\n--- K. Reports ---");
var reports = new ReportService(db);

var wideFrom = DateTime.Today.AddYears(-1);
var wideTo = DateTime.Today.AddYears(1);
var anchor = await db.Appointments.MaxAsync(a => a.AppointmentDateTime); // seeded "tomorrow" slot
var anchorDay = anchor.Date;
var billAnchor = await db.Bills.MaxAsync(b => b.BillDate);               // seeded "now" bill

// ---- R1: appointments by status ----
var statusWide = await reports.GetAppointmentStatusReportAsync(wideFrom, wideTo);
Check("status report: 3 rows", statusWide.Count == 3);
Check("status report: order Scheduled, Completed, Cancelled",
      statusWide.Select(r => r.Status).SequenceEqual(new[] { "Scheduled", "Completed", "Cancelled" }));
Check("status report: 5 scheduled, 2 completed, 1 cancelled",
      statusWide[0].Count == 5 && statusWide[1].Count == 2 && statusWide[2].Count == 1);
Check("status report: counts sum to 8", statusWide.Sum(r => r.Count) == 8);

var statusAnchor = await reports.GetAppointmentStatusReportAsync(anchorDay, anchorDay);
Check("status report period filter (anchor day): 2 scheduled",
      statusAnchor.Count == 1 && statusAnchor[0].Status == "Scheduled" && statusAnchor[0].Count == 2);

var reversed = await reports.GetAppointmentStatusReportAsync(anchorDay, anchorDay.AddDays(-1));
Check("reversed range treated as a single day", reversed.Sum(r => r.Count) == 2);

// ---- R2: doctor workload ----
var workload = await reports.GetDoctorWorkloadReportAsync(wideFrom, wideTo);
Check("workload: 6 doctors", workload.Count == 6);
Check("workload: totals sum to 8", workload.Sum(r => r.Total) == 8);
Check("workload: statuses add up to totals",
      workload.All(r => r.Scheduled + r.Completed + r.Cancelled == r.Total));
Check("workload: department names present", workload.All(r => r.DepartmentName.Length > 0));
var aliceRow = workload.Single(r => r.DoctorName == "Dr. Alice Mensah");
Check("workload: Alice = 2 scheduled", aliceRow.Total == 2 && aliceRow.Scheduled == 2);
var danielRow = workload.Single(r => r.DoctorName == "Dr. Daniel Kimani");
Check("workload: Daniel = 1 completed + 1 cancelled",
      danielRow.Total == 2 && danielRow.Completed == 1 && danielRow.Cancelled == 1);
Check("workload: busiest doctor first", workload[0].Total >= workload[^1].Total);

var workloadAnchor = await reports.GetDoctorWorkloadReportAsync(anchorDay, anchorDay);
Check("workload period filter: only Esther + Farid have 1 each",
      workloadAnchor.Sum(r => r.Total) == 2
      && workloadAnchor.Single(r => r.DoctorName == "Dr. Esther Mwangi").Total == 1
      && workloadAnchor.Single(r => r.DoctorName == "Dr. Farid Hassan").Total == 1);

// ---- R3: department summary ----
var deptReport = await reports.GetDepartmentReportAsync(wideFrom, wideTo);
Check("department report: 5 rows", deptReport.Count == 5);
Check("department report: doctors sum to 6", deptReport.Sum(r => r.Doctors) == 6);
Check("department report: appointments sum to 8", deptReport.Sum(r => r.Appointments) == 8);
var pedsRow = deptReport.Single(r => r.DepartmentName == "Pediatrics");
Check("department report: Pediatrics = 2 doctors, 3 appointments",
      pedsRow.Doctors == 2 && pedsRow.Appointments == 3);
Check("department report: locations present", deptReport.All(r => r.Location.Length > 0));

var deptAnchor = await reports.GetDepartmentReportAsync(anchorDay, anchorDay);
Check("department report period filter: 2 appointments total",
      deptAnchor.Sum(r => r.Appointments) == 2);

// ---- R4: billing & revenue ----
var revenue = await reports.GetRevenueReportAsync(wideFrom, wideTo);
Check("revenue report: 3 methods", revenue.Count == 3);
Check("revenue report: ordered by total paid",
      revenue.Select(r => r.TotalPaid).SequenceEqual(revenue.Select(r => r.TotalPaid).OrderByDescending(v => v)));
Check("revenue report: exact amounts (Card 1200, Bank 300, Cash 200)",
      revenue[0] is { PaymentMethod: "Card", Payments: 1, TotalPaid: 1200.00m }
      && revenue[1] is { PaymentMethod: "BankTransfer", Payments: 1, TotalPaid: 300.00m }
      && revenue[2] is { PaymentMethod: "Cash", Payments: 1, TotalPaid: 200.00m });
Check("revenue report: total collected 1700", revenue.Sum(r => r.TotalPaid) == 1700.00m);

// ---- summary KPIs ----
var summary = await reports.GetSummaryAsync(wideFrom, wideTo);
Check("summary: 8 patients, 6 doctors", summary.TotalPatients == 8 && summary.TotalDoctors == 6);
Check("summary: 8 appointments in wide period", summary.AppointmentsInPeriod == 8);
Check("summary: billed 2035.50", summary.BilledInPeriod == 2035.50m);
Check("summary: collected 1700.00", summary.CollectedInPeriod == 1700.00m);
Check("summary: outstanding 335.50", summary.OutstandingTotal == 335.50m);

var summaryNarrow = await reports.GetSummaryAsync(billAnchor.Date, billAnchor.Date);
Check("summary period filter: billed 85.00 on the newest bill's day",
      summaryNarrow.BilledInPeriod == 85.00m);
Check("summary period filter: collected 0 on that day (payments were earlier)",
      summaryNarrow.CollectedInPeriod == 0m);
Check("summary period filter: 3 appointments on the seed day",
      summaryNarrow.AppointmentsInPeriod == 3);

// ---- determinism + read-only guarantee ----
var workloadAgain = await reports.GetDoctorWorkloadReportAsync(wideFrom, wideTo);
Check("reports are deterministic", workload.SequenceEqual(workloadAgain));
Check("reports never write (counts unchanged)",
      await db.Patients.CountAsync() == 8
      && await db.Appointments.CountAsync() == 8
      && await db.Bills.CountAsync() == 4
      && await db.Payments.CountAsync() == 3
      && await db.Doctors.CountAsync() == 6
      && await db.Departments.CountAsync() == 5);

// ================= L. Role authorization (Admin vs Staff) =================
Console.WriteLine("\n--- L. Role authorization ---");

var staffSeed = await db.Users.AsNoTracking().FirstAsync(u => u.Username == "staff");
SessionManager.Start(staffSeed);
Check("staff session active", SessionManager.IsLoggedIn && !SessionManager.IsAdmin);

// Reads stay open to Staff.
Check("staff can list patients", (await patients.GetAllAsync()).Count == 8);
Check("staff can list doctors", (await doctors.GetAllAsync()).Count == 6);
Check("staff can list departments", (await departments2.GetAllAsync()).Count == 5);

// Staff CAN register patients (daily front-desk work).
var staffPatient = new Patient
{
    FullName = "Staff Added Patient",
    Gender = Patient.GenderMale,
    DateOfBirth = new DateTime(1990, 1, 1),
    Address = "1 Staff Street",
    PhoneNumber = "0799000333"
};
var staffAdd = await patients.SaveAsync(staffPatient, isNew: true);
Check("staff can register a patient", staffAdd.Success && staffPatient.PatientId > 0);
Check("patient count now 9", await db.Patients.CountAsync() == 9);

// Staff CANNOT delete patients.
var staffDelete = await patients.DeleteAsync(staffPatient.PatientId);
Check("staff cannot delete patients", !staffDelete.Success
      && staffDelete.ErrorMessage.Contains("Only administrators can delete patients"));
Check("patient survives the refused delete",
      await db.Patients.AnyAsync(p => p.PatientId == staffPatient.PatientId));

// Staff CANNOT manage doctors (master data).
var staffDocAdd = await doctors.SaveAsync(new Doctor
{
    FullName = "Dr. Staff Attempt", Specialization = "Test",
    PhoneNumber = "0711000007", Email = "staffattempt@hms.example", DepartmentId = 1
}, isNew: true);
Check("staff cannot add doctors", !staffDocAdd.Success
      && staffDocAdd.ErrorMessage.Contains("Only administrators can add doctors"));

var staffDocEdit = await doctors.SaveAsync(new Doctor
{
    DoctorId = 1, FullName = "Hacked Name", Specialization = "X",
    PhoneNumber = "0711000001", Email = "alice.mensah@hms.example", DepartmentId = 1
}, isNew: false);
Check("staff cannot edit doctors", !staffDocEdit.Success
      && staffDocEdit.ErrorMessage.Contains("Only administrators can edit doctors"));
Check("seed doctor untouched by refused edit",
      (await db.Doctors.AsNoTracking().FirstAsync(d => d.DoctorId == 1)).FullName == "Dr. Alice Mensah");

var staffDocDelete = await doctors.DeleteAsync(1);
Check("staff cannot delete doctors", !staffDocDelete.Success
      && staffDocDelete.ErrorMessage.Contains("Only administrators can delete doctors"));

// Staff CANNOT manage departments (master data).
var staffDeptAdd = await departments2.SaveAsync(new Department { Name = "Staff Invented Dept" }, isNew: true);
Check("staff cannot add departments", !staffDeptAdd.Success
      && staffDeptAdd.ErrorMessage.Contains("Only administrators can add departments"));

var staffDeptEdit = await departments2.SaveAsync(new Department
{
    DepartmentId = 1, Name = "Hacked Dept"
}, isNew: false);
Check("staff cannot edit departments", !staffDeptEdit.Success
      && staffDeptEdit.ErrorMessage.Contains("Only administrators can edit departments"));
Check("seed department untouched by refused edit",
      (await db.Departments.AsNoTracking().FirstAsync(d => d.DepartmentId == 1)).Name == "Pediatrics");

var staffDeptDelete = await departments2.DeleteAsync(1);
Check("staff cannot delete departments", !staffDeptDelete.Success
      && staffDeptDelete.ErrorMessage.Contains("Only administrators can delete departments"));

// Staff CAN do daily operations (appointments stay open to both roles).
var staffAppointment = new Appointment
{
    PatientId = 1, DoctorId = 6,
    AppointmentDateTime = DateTime.Today.AddDays(3).AddHours(9),
    Notes = "TESTL staff booked"
};
Check("staff can book appointments", (await appointments.SaveAsync(staffAppointment, isNew: true)).Success);
Check("appointment count now 9", await db.Appointments.CountAsync() == 9);

// Back to Admin: full rights restored.
var adminSessionL = await db.Users.AsNoTracking().FirstAsync(u => u.Username == "admin");
SessionManager.Start(adminSessionL);
Check("admin session restored", SessionManager.IsAdmin);

var adminDelete = await patients.DeleteAsync(staffPatient.PatientId);
Check("admin CAN delete the staff-created patient", adminDelete.Success);

// Clean the staff appointment first (FK Restrict keeps it tied to patient 1
// only, but the suite must return to exact seed state anyway).
db.ChangeTracker.Clear();
var staffApptRows = await db.Appointments
    .Where(a => a.Notes != null && a.Notes.StartsWith("TESTL"))
    .ToListAsync();
db.Appointments.RemoveRange(staffApptRows);
await db.SaveChangesAsync();

Check("counts restored to seed (8 patients, 8 appointments, 8 doctors, 5 departments)",
      await db.Patients.CountAsync() == 8
      && await db.Appointments.CountAsync() == 8
      && await db.Doctors.CountAsync() == 6
      && await db.Departments.CountAsync() == 5);

// ================= M. User management & passwords =================
Console.WriteLine("\n--- M. User management & passwords ---");
var users2 = new UserService(new UserRepository(db));

// Remove leftovers from a previous failed run, then restore the seed
// account state (roles, flags and passwords) so assertions are exact.
db.ChangeTracker.Clear();
var leftoverUsers = await db.Users
    .Where(u => u.Username.ToLower().StartsWith("testuser"))
    .ToListAsync();
if (leftoverUsers.Count > 0)
{
    db.Users.RemoveRange(leftoverUsers);
    await db.SaveChangesAsync();
}

async Task RestoreSeedAccountsAsync()
{
    db.ChangeTracker.Clear();
    var adminRow = await db.Users.FirstAsync(u => u.Username == "admin");
    adminRow.Role = User.RoleAdmin;
    adminRow.IsActive = true;
    adminRow.FullName = "System Administrator";
    adminRow.PasswordHash = PasswordHasher.Hash("Admin@123");
    var staffRow = await db.Users.FirstAsync(u => u.Username == "staff");
    staffRow.Role = User.RoleStaff;
    staffRow.IsActive = true;
    staffRow.PasswordHash = PasswordHasher.Hash("Staff@123");
    await db.SaveChangesAsync();
    db.ChangeTracker.Clear();
}
await RestoreSeedAccountsAsync();

Check("user baseline restored (2 accounts)", await db.Users.CountAsync() == 2);

// ---- listing & search ----
var allUsers = await users2.GetAllAsync();
Check("list all accounts (2), ordered by username",
      allUsers.Count == 2 && allUsers[0].Username == "admin" && allUsers[1].Username == "staff");
Check("grid DTO carries no password material",
      typeof(UserListItem).GetProperties().All(p => !p.Name.Contains("Password")));
Check("search by username", (await users2.SearchAsync("staff")).Count == 1);
Check("search by role", (await users2.SearchAsync("Admin")).Count == 1);
Check("empty search returns all", (await users2.SearchAsync("")).Count == 2);
Check("no match returns empty", (await users2.SearchAsync("zzznotfound")).Count == 0);

// ---- create validation (no writes) ----
var adminId = allUsers.Single(u => u.Username == "admin").UserId;
var staffId = allUsers.Single(u => u.Username == "staff").UserId;

async Task<ServiceResult<User>> TryCreate(string username, string fullName, string role,
                                          string password, string confirm)
    => await users2.CreateAsync(new User
    {
        Username = username, FullName = fullName, Role = role, IsActive = true
    }, password, confirm);

var u1 = await TryCreate("", "X", User.RoleStaff, "TestPass123", "TestPass123");
Check("blank username rejected", !u1.Success && u1.ErrorMessage.Contains("Username is required"));
var u2 = await TryCreate("ab", "X", User.RoleStaff, "TestPass123", "TestPass123");
Check("username under 3 chars rejected", !u2.Success && u2.ErrorMessage.Contains("between 3 and 50"));
var u3 = await TryCreate("bad user!", "X", User.RoleStaff, "TestPass123", "TestPass123");
Check("invalid username characters rejected", !u3.Success && u3.ErrorMessage.Contains("letters, digits"));
var u4 = await TryCreate("testuser1", "  ", User.RoleStaff, "TestPass123", "TestPass123");
Check("blank full name rejected", !u4.Success && u4.ErrorMessage.Contains("Full name is required"));
var u5 = await TryCreate("testuser1", new string('n', 101), User.RoleStaff, "TestPass123", "TestPass123");
Check("full name over 100 rejected", !u5.Success && u5.ErrorMessage.Contains("100 characters"));
var u6 = await TryCreate("testuser1", "X", "SuperUser", "TestPass123", "TestPass123");
Check("invalid role rejected", !u6.Success && u6.ErrorMessage.Contains("Admin or Staff"));
var u7 = await TryCreate("testuser1", "X", User.RoleStaff, "short1", "short1");
Check("password under 8 rejected", !u7.Success && u7.ErrorMessage.Contains("between 8 and 100"));
var u8 = await TryCreate("testuser1", "X", User.RoleStaff, "abcdefgh", "abcdefgh");
Check("password without digit rejected", !u8.Success && u8.ErrorMessage.Contains("letter and one digit"));
var u9 = await TryCreate("testuser1", "X", User.RoleStaff, "12345678", "12345678");
Check("password without letter rejected", !u9.Success && u9.ErrorMessage.Contains("letter and one digit"));
var u10 = await TryCreate("testuser1", "X", User.RoleStaff, "TestPass123", "TestPass999");
Check("password confirmation mismatch rejected", !u10.Success && u10.ErrorMessage.Contains("does not match"));
var u11 = await TryCreate("admin", "X", User.RoleStaff, "TestPass123", "TestPass123");
Check("duplicate username rejected (seed)", !u11.Success && u11.ErrorMessage.Contains("already taken"));
Check("rejected creates wrote nothing", await db.Users.CountAsync() == 2);

// ---- create ----
var newUser = new User
{
    Username = "testuser1",
    FullName = "Test User One",
    Role = User.RoleStaff,
    IsActive = true
};
var createdUser = await users2.CreateAsync(newUser, "TestPass123", "TestPass123");
Check("create account", createdUser.Success && newUser.UserId > 0);
Check("account count now 3", await db.Users.CountAsync() == 3);

var stored = await db.Users.AsNoTracking().FirstAsync(u => u.Username == "testuser1");
Check("password stored as hash, not plaintext",
      stored.PasswordHash != "TestPass123" && PasswordHasher.Verify("TestPass123", stored.PasswordHash));
Check("new account can log in", (await auth.LoginAsync("testuser1", "TestPass123")).Success);
Check("wrong password refused", !(await auth.LoginAsync("testuser1", "nope")).Success);
var dup = await TryCreate("TESTUSER1", "X", User.RoleStaff, "TestPass123", "TestPass123");
Check("duplicate username rejected (case-insensitive)", !dup.Success && dup.ErrorMessage.Contains("already taken"));

// ---- update: profile & role ----
var update1 = await users2.UpdateAsync(new User
{
    UserId = newUser.UserId, Username = "testuser1",
    FullName = "Test User Renamed", Role = User.RoleStaff, IsActive = true
});
Check("rename full name", update1.Success);
Check("rename persisted", (await db.Users.AsNoTracking().FirstAsync(u => u.UserId == newUser.UserId)).FullName == "Test User Renamed");

var promote = await users2.UpdateAsync(new User
{
    UserId = newUser.UserId, Username = "testuser1",
    FullName = "Test User Renamed", Role = User.RoleAdmin, IsActive = true
});
Check("promote Staff -> Admin allowed", promote.Success);

var demote = await users2.UpdateAsync(new User
{
    UserId = newUser.UserId, Username = "testuser1",
    FullName = "Test User Renamed", Role = User.RoleStaff, IsActive = true
});
Check("demote Admin -> Staff allowed while another admin exists", demote.Success);

// ---- self-lockout guards (session = admin) ----
Check("session is admin", SessionManager.IsAdmin);
var selfRole = await users2.UpdateAsync(new User
{
    UserId = adminId, Username = "admin",
    FullName = "System Administrator", Role = User.RoleStaff, IsActive = true
});
Check("cannot change own role", !selfRole.Success && selfRole.ErrorMessage.Contains("own role or status"));
var selfDisable = await users2.UpdateAsync(new User
{
    UserId = adminId, Username = "admin",
    FullName = "System Administrator", Role = User.RoleAdmin, IsActive = false
});
Check("cannot disable own account", !selfDisable.Success && selfDisable.ErrorMessage.Contains("own role or status"));
Check("own account untouched by refusals",
      (await db.Users.AsNoTracking().FirstAsync(u => u.UserId == adminId)) is { Role: "Admin", IsActive: true });
var selfRename = await users2.UpdateAsync(new User
{
    UserId = adminId, Username = "admin",
    FullName = "Admin Renamed", Role = User.RoleAdmin, IsActive = true
});
Check("own full name can still be edited", selfRename.Success);

// ---- last-admin guard (stale session scenario) ----
var adminTwo = new User
{
    Username = "testuser2", FullName = "Test Admin Two",
    Role = User.RoleAdmin, IsActive = true
};
Check("create a second admin", (await users2.CreateAsync(adminTwo, "TestPass456", "TestPass456")).Success);

// Simulate a stale session: demote the SIGNED-IN admin directly in the DB,
// so testuser2 becomes the only active administrator while the session
// still claims to be admin.
db.ChangeTracker.Clear();
var adminRowRaw = await db.Users.FirstAsync(u => u.Username == "admin");
adminRowRaw.Role = User.RoleStaff;
await db.SaveChangesAsync();
db.ChangeTracker.Clear();
Check("stale state: only testuser2 is an active admin",
      await db.Users.CountAsync(u => u.IsActive && u.Role == User.RoleAdmin) == 1);

var guardRole = await users2.UpdateAsync(new User
{
    UserId = adminTwo.UserId, Username = "testuser2",
    FullName = "Test Admin Two", Role = User.RoleStaff, IsActive = true
});
Check("last admin cannot be demoted", !guardRole.Success
      && guardRole.ErrorMessage.Contains("at least one active administrator"));
var guardDisable = await users2.UpdateAsync(new User
{
    UserId = adminTwo.UserId, Username = "testuser2",
    FullName = "Test Admin Two", Role = User.RoleAdmin, IsActive = false
});
Check("last admin cannot be disabled", !guardDisable.Success
      && guardDisable.ErrorMessage.Contains("at least one active administrator"));
Check("last admin still intact",
      (await db.Users.AsNoTracking().FirstAsync(u => u.UserId == adminTwo.UserId)) is { Role: "Admin", IsActive: true });

// Restore the signed-in admin, then demotion of testuser2 is allowed again.
db.ChangeTracker.Clear();
var adminRowBack = await db.Users.FirstAsync(u => u.Username == "admin");
adminRowBack.Role = User.RoleAdmin;
await db.SaveChangesAsync();
db.ChangeTracker.Clear();
var demoteTwo = await users2.UpdateAsync(new User
{
    UserId = adminTwo.UserId, Username = "testuser2",
    FullName = "Test Admin Two", Role = User.RoleStaff, IsActive = true
});
Check("second admin demoted once a real admin remains", demoteTwo.Success);

// ---- disabled account cannot log in ----
var disableOne = await users2.UpdateAsync(new User
{
    UserId = newUser.UserId, Username = "testuser1",
    FullName = "Test User Renamed", Role = User.RoleStaff, IsActive = false
});
Check("disable an account", disableOne.Success);
var disabledLogin = await auth.LoginAsync("testuser1", "TestPass123");
Check("disabled account refused at login", !disabledLogin.Success
      && disabledLogin.ErrorMessage.Contains("disabled"));
var enableOne = await users2.UpdateAsync(new User
{
    UserId = newUser.UserId, Username = "testuser1",
    FullName = "Test User Renamed", Role = User.RoleStaff, IsActive = true
});
Check("re-enable an account", enableOne.Success);
Check("re-enabled account logs in again", (await auth.LoginAsync("testuser1", "TestPass123")).Success);

// ---- admin resets another account's password ----
var reset1 = await users2.ResetPasswordAsync(newUser.UserId, "NewPass456", "NewPass456");
Check("admin can reset a password", reset1.Success);
Check("old password no longer works", !(await auth.LoginAsync("testuser1", "TestPass123")).Success);
Check("new password works", (await auth.LoginAsync("testuser1", "NewPass456")).Success);
var resetWeak = await users2.ResetPasswordAsync(newUser.UserId, "weak", "weak");
Check("weak reset password rejected", !resetWeak.Success && resetWeak.ErrorMessage.Contains("between 8 and 100"));
var resetMissing = await users2.ResetPasswordAsync(999999, "NewPass456", "NewPass456");
Check("reset of missing account handled", !resetMissing.Success && resetMissing.ErrorMessage.Contains("no longer exists"));

// ---- Staff cannot manage accounts, but CAN change own password ----
var staffSession = await db.Users.AsNoTracking().FirstAsync(u => u.Username == "staff");
SessionManager.Start(staffSession);
Check("staff session active", !SessionManager.IsAdmin);

var staffCreate = await TryCreate("testuser3", "X", User.RoleStaff, "TestPass123", "TestPass123");
Check("staff cannot create accounts", !staffCreate.Success
      && staffCreate.ErrorMessage.Contains("Only administrators can manage user accounts"));
var staffUpdate = await users2.UpdateAsync(new User
{
    UserId = newUser.UserId, Username = "testuser1",
    FullName = "Hacked", Role = User.RoleStaff, IsActive = true
});
Check("staff cannot edit accounts", !staffUpdate.Success
      && staffUpdate.ErrorMessage.Contains("Only administrators can manage user accounts"));
var staffReset = await users2.ResetPasswordAsync(newUser.UserId, "NewPass456", "NewPass456");
Check("staff cannot reset passwords", !staffReset.Success
      && staffReset.ErrorMessage.Contains("Only administrators can reset passwords"));
Check("staff can still VIEW accounts", (await users2.GetAllAsync()).Count == 4);

var ownWrong = await users2.ChangeOwnPasswordAsync("WrongPass1", "StaffNew1x", "StaffNew1x");
Check("wrong current password refused", !ownWrong.Success && ownWrong.ErrorMessage.Contains("current password is incorrect"));
var ownWeak = await users2.ChangeOwnPasswordAsync("Staff@123", "weak", "weak");
Check("weak own password refused", !ownWeak.Success && ownWeak.ErrorMessage.Contains("between 8 and 100"));
var ownMismatch = await users2.ChangeOwnPasswordAsync("Staff@123", "StaffNew1x", "StaffNew9x");
Check("own password confirmation mismatch refused", !ownMismatch.Success && ownMismatch.ErrorMessage.Contains("does not match"));
var ownSame = await users2.ChangeOwnPasswordAsync("Staff@123", "Staff@123", "Staff@123");
Check("own password must differ from current", !ownSame.Success && ownSame.ErrorMessage.Contains("must differ"));
var ownOk = await users2.ChangeOwnPasswordAsync("Staff@123", "StaffNew1x", "StaffNew1x");
Check("staff changed own password", ownOk.Success);
Check("old staff password refused after change", !(await auth.LoginAsync("staff", "Staff@123")).Success);
Check("new staff password accepted", (await auth.LoginAsync("staff", "StaffNew1x")).Success);

// Restore the staff password for the next run.
var staffBack = await users2.ChangeOwnPasswordAsync("StaffNew1x", "Staff@123", "Staff@123");
Check("staff password restored", staffBack.Success
      && (await auth.LoginAsync("staff", "Staff@123")).Success);

// ---- admin changes own password ----
var adminSession = await db.Users.AsNoTracking().FirstAsync(u => u.Username == "admin");
SessionManager.Start(adminSession);
var adminOwn = await users2.ChangeOwnPasswordAsync("Admin@123", "AdminNew1x", "AdminNew1x");
Check("admin changed own password", adminOwn.Success);
Check("old admin password refused", !(await auth.LoginAsync("admin", "Admin@123")).Success);
Check("new admin password accepted", (await auth.LoginAsync("admin", "AdminNew1x")).Success);
var adminBack = await users2.ChangeOwnPasswordAsync("AdminNew1x", "Admin@123", "Admin@123");
Check("admin password restored", adminBack.Success
      && (await auth.LoginAsync("admin", "Admin@123")).Success);

// ---- cleanup: remove test accounts, restore exact seed state ----
db.ChangeTracker.Clear();
var testAccounts = await db.Users
    .Where(u => u.Username.ToLower().StartsWith("testuser"))
    .ToListAsync();
db.Users.RemoveRange(testAccounts);
await db.SaveChangesAsync();

db.ChangeTracker.Clear();
var finalAdmin = await db.Users.FirstAsync(u => u.Username == "admin");
finalAdmin.FullName = "System Administrator";
finalAdmin.Role = User.RoleAdmin;
finalAdmin.IsActive = true;
finalAdmin.PasswordHash = PasswordHasher.Hash("Admin@123");
var finalStaff = await db.Users.FirstAsync(u => u.Username == "staff");
finalStaff.Role = User.RoleStaff;
finalStaff.IsActive = true;
finalStaff.PasswordHash = PasswordHasher.Hash("Staff@123");
await db.SaveChangesAsync();
db.ChangeTracker.Clear();

Check("test accounts removed (2 remain)", await db.Users.CountAsync() == 2 && testAccounts.Count == 2);
Check("seed logins work after cleanup",
      (await auth.LoginAsync("admin", "Admin@123")).Success
      && (await auth.LoginAsync("staff", "Staff@123")).Success);
Check("seed roles and flags correct",
      (await db.Users.AsNoTracking().FirstAsync(u => u.Username == "admin")) is { Role: "Admin", IsActive: true }
      && (await db.Users.AsNoTracking().FirstAsync(u => u.Username == "staff")) is { Role: "Staff", IsActive: true });

// Leave the suite in an admin session, like before this section.
var adminFinalSession = await db.Users.AsNoTracking().FirstAsync(u => u.Username == "admin");
SessionManager.Start(adminFinalSession);
Check("admin session restored for any later checks", SessionManager.IsAdmin);

Check("no other entity was touched by section M",
      await db.Patients.CountAsync() == 8
      && await db.Appointments.CountAsync() == 8
      && await db.Bills.CountAsync() == 4
      && await db.Payments.CountAsync() == 3);

// ================= N. Logging & hardening =================
Console.WriteLine("\n--- N. Logging & hardening ---");

// Snapshot the daily log so the section can restore it exactly.
var logPath = AppLogger.LogFilePath;
var logExisted = File.Exists(logPath);
var logOriginal = logExisted ? File.ReadAllText(logPath) : string.Empty;

// ---- file mechanics ----
Check("log directory is 'logs'", AppLogger.LogDirectory.EndsWith("logs"));
AppLogger.Log("TEST", "N-marker-basic");
Check("log file created and line appended",
      File.Exists(logPath) && File.ReadAllText(logPath).Contains("N-marker-basic"));
var firstLine = File.ReadAllLines(logPath).First(l => l.Contains("N-marker-basic"));
Check("log line has timestamp and level",
      firstLine.Contains("[TEST]") && firstLine.Length > 20);

// The logger must never throw, whatever the message contains.
object? weirdResult = null;
try
{
    AppLogger.Log("TEST", "weird \r\n message with \"quotes\" and unicode \u2603");
    weirdResult = "ok";
}
catch { weirdResult = "threw"; }
Check("logger never throws on odd content", (string?)weirdResult == "ok");

// ---- thread safety (WinForms events can arrive on different threads) ----
var parallelIds = Enumerable.Range(0, 50).Select(i => $"N-parallel-{i}").ToArray();
await Task.WhenAll(parallelIds.Select(id => Task.Run(() => AppLogger.Log("TEST", id))));
var logAfterParallel = File.ReadAllText(logPath);
Check("50 concurrent writes all landed", parallelIds.All(id => logAfterParallel.Contains(id)));

// ---- LogError carries the exception detail ----
AppLogger.LogError("TEST", new InvalidOperationException("boom-detail-42"));
Check("LogError records context and exception text",
      File.ReadAllText(logPath).Contains("[ERROR] TEST: System.InvalidOperationException: boom-detail-42"));

// ---- failed logins are logged, passwords are NOT ----
var ghost = await auth.LoginAsync("ghostuser", "SuperSecret99!");
var logAfterGhost = File.ReadAllText(logPath);
Check("failed login for unknown user logged",
      !ghost.Success && logAfterGhost.Contains("Failed login attempt for username 'ghostuser'"));
Check("attempted password never written to the log",
      !logAfterGhost.Contains("SuperSecret99!"));

var badStaff = await auth.LoginAsync("staff", "WrongPass!xyz");
var logAfterStaff = File.ReadAllText(logPath);
Check("wrong password for existing user logged",
      !badStaff.Success && logAfterStaff.Contains("Failed login attempt for username 'staff'"));
Check("wrong password value never written", !logAfterStaff.Contains("WrongPass!xyz"));

var goodLogin = await auth.LoginAsync("admin", "Admin@123");
Check("successful login logged without secrets",
      goodLogin.Success && File.ReadAllText(logPath).Contains("User 'admin' logged in.")
      && !File.ReadAllText(logPath).Contains("Admin@123"));

// ---- restore the log file exactly as it was before this section ----
if (logExisted)
{
    File.WriteAllText(logPath, logOriginal);
}
else if (File.Exists(logPath))
{
    File.Delete(logPath);
}
Check("log snapshot restored",
      File.Exists(logPath) == logExisted && (!logExisted || File.ReadAllText(logPath) == logOriginal));

// Section N must not have touched any business data.
Check("section N left business data untouched",
      await db.Users.CountAsync() == 2
      && await db.Patients.CountAsync() == 8
      && await db.Appointments.CountAsync() == 8
      && await db.Bills.CountAsync() == 4);

Console.WriteLine(failures == 0 ? "\nALL TESTS PASSED" : $"\n{failures} TEST(S) FAILED");
return failures == 0 ? 0 : 1;
