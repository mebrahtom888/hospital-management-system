using System.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Tests;

/// <summary>
/// Pure offline unit tests (no SQL Server required) covering new &amp; core
/// business rules, security helpers, and service validation via in-memory fakes.
/// Run with: dotnet run --project tests/HospitalManagementSystem.Tests -- --unit
/// </summary>
public static class OfflineUnitTests
{
    public static async Task<int> RunAsync()
    {
        var failures = 0;
        void Check(string name, bool condition)
        {
            Console.WriteLine($"{(condition ? "PASS" : "FAIL")}  {name}");
            if (!condition) failures++;
        }

        Console.WriteLine("--- Offline Unit Verification ---");

        // 1. CsvHelper formula-injection & RFC escaping
        Check("CSV escapes = formula", CsvHelper.EscapeCell("=CMD|'/C calc'!A0") == "'=CMD|'/C calc'!A0");
        Check("CSV escapes + formula", CsvHelper.EscapeCell("+1+1") == "'+1+1");
        Check("CSV escapes - formula", CsvHelper.EscapeCell("-10") == "'-10");
        Check("CSV escapes @ formula", CsvHelper.EscapeCell("@SUM(A1)") == "'@SUM(A1)");
        Check("CSV quotes commas & quotes", CsvHelper.EscapeCell("A, \"B\"") == "\"A, \"\"B\"\"\"");
        Check("CSV leaves normal text plain", CsvHelper.EscapeCell("Cardiology") == "Cardiology");

        // 2. PasswordHasher & ValidationHelper
        var hash = PasswordHasher.Hash("SecurePass1");
        Check("PasswordHasher roundtrip", PasswordHasher.Verify("SecurePass1", hash));
        Check("PasswordHasher rejects wrong password", !PasswordHasher.Verify("SecurePass2", hash));
        Check("ValidationHelper valid phone", ValidationHelper.IsValidPhone("+254 711-000-001"));
        Check("ValidationHelper rejects short phone", !ValidationHelper.IsValidPhone("12345"));
        Check("ValidationHelper valid email", ValidationHelper.IsValidEmail("doc@hms.example"));
        Check("ValidationHelper rejects bad email", !ValidationHelper.IsValidEmail("not-an-email"));

        // 3. DoctorService duplicate-email pre-check
        SessionManager.Start(new User { UserId = 1, Username = "admin", FullName = "Admin", Role = User.RoleAdmin, IsActive = true });
        var docRepo = new FakeDoctorRepo();
        var deptRepo = new FakeDepartmentRepo();
        var docService = new DoctorService(docRepo, deptRepo);

        var dupDoc = await docService.SaveAsync(new Doctor
        {
            FullName = "Dr. Dup",
            Specialization = "Cardiology",
            PhoneNumber = "0711000099",
            Email = "ALICE.MENSAH@HMS.EXAMPLE",
            DepartmentId = 1
        }, isNew: true);
        Check("DoctorService pre-check blocks duplicate email (case-insensitive)",
            !dupDoc.Success && dupDoc.ErrorMessage.Contains("already exists"));

        // 4. AdmissionService room occupancy conflict check
        var admRepo = new FakeAdmissionRepo();
        var patRepo = new FakePatientRepo();
        var admService = new AdmissionService(admRepo, patRepo);

        var roomBlocked = await admService.SaveAsync(new Admission
        {
            PatientId = 2,
            AdmissionDate = DateTime.Now,
            Ward = "general ward",
            RoomNumber = "g-12"
        }, isNew: true);
        Check("AdmissionService blocks active room double-occupancy (case-insensitive)",
            !roomBlocked.Success && roomBlocked.ErrorMessage.Contains("already occupied"));

        var roomAllowed = await admService.SaveAsync(new Admission
        {
            PatientId = 2,
            AdmissionDate = DateTime.Now,
            Ward = "General Ward",
            RoomNumber = "G-15"
        }, isNew: true);
        Check("AdmissionService allows free room", roomAllowed.Success);

        // 5. BillService patient-change lock + VoidPaymentAsync + derived status
        var billRepo = new FakeBillRepo();
        var payRepo = new FakePaymentRepo(billRepo);
        var billService = new BillService(billRepo, payRepo, patRepo);

        var patientChangeBlocked = await billService.SaveAsync(new Bill
        {
            BillId = 1,
            PatientId = 2,
            ServiceDescription = "Ward stay",
            TotalAmount = 500m,
            BillDate = DateTime.Today
        }, isNew: false);
        Check("BillService blocks changing patient on bill with payments",
            !patientChangeBlocked.Success && patientChangeBlocked.ErrorMessage.Contains("already has payments"));

        var addPay = await billService.AddPaymentAsync(new Payment
        {
            BillId = 1,
            AmountPaid = 300m,
            PaymentDate = DateTime.Today,
            PaymentMethod = Payment.MethodCard
        });
        Check("BillService settles bill to Paid", addPay.Success && billRepo.Bill1.Status == Bill.StatusPaid);

        // Staff cannot void payment
        SessionManager.Start(new User { UserId = 2, Username = "staff", FullName = "Staff", Role = User.RoleStaff, IsActive = true });
        var staffVoid = await billService.VoidPaymentAsync(addPay.Data!.PaymentId);
        Check("Staff cannot void payments", !staffVoid.Success && staffVoid.ErrorMessage.Contains("Only administrators"));

        // Admin can void payment -> Paid back to Partial -> Unpaid
        SessionManager.Start(new User { UserId = 1, Username = "admin", FullName = "Admin", Role = User.RoleAdmin, IsActive = true });
        var adminVoid1 = await billService.VoidPaymentAsync(addPay.Data!.PaymentId);
        Check("Admin void recalculates Paid -> Partial", adminVoid1.Success && billRepo.Bill1.Status == Bill.StatusPartial);

        var adminVoid2 = await billService.VoidPaymentAsync(1);
        Check("Admin void recalculates Partial -> Unpaid", adminVoid2.Success && billRepo.Bill1.Status == Bill.StatusUnpaid);

        // 6. AppLogger.Audit records actor & action without errors
        AppLogger.Audit("OfflineTest.Run", "checks=ok");
        Check("AppLogger.Audit writes safely", File.Exists(AppLogger.LogFilePath)
            && File.ReadAllText(AppLogger.LogFilePath).Contains("[AUDIT] actor='admin' action='OfflineTest.Run'"));

        SessionManager.Clear();
        Console.WriteLine(failures == 0 ? "\nOFFLINE UNIT TESTS PASSED" : $"\n{failures} OFFLINE TEST(S) FAILED");
        return failures == 0 ? 0 : 1;
    }

    private sealed class FakeTx : IRepositoryTransaction
    {
        public Task CommitAsync() => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeDoctorRepo : IDoctorRepository
    {
        public Task<IReadOnlyList<Doctor>> ListAsync() => Task.FromResult<IReadOnlyList<Doctor>>([]);
        public Task<Doctor?> FindAsync(int id) => Task.FromResult<Doctor?>(null);
        public Task AddAsync(Doctor entity) => Task.CompletedTask;
        public void Remove(Doctor entity) { }
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<IRepositoryTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
            => Task.FromResult<IRepositoryTransaction>(new FakeTx());
        public Task<IReadOnlyList<Doctor>> ListWithDepartmentAsync() => Task.FromResult<IReadOnlyList<Doctor>>([]);
        public Task<IReadOnlyList<Doctor>> SearchWithDepartmentAsync(string term) => Task.FromResult<IReadOnlyList<Doctor>>([]);
        public Task<int> GetAppointmentsCountAsync(int doctorId) => Task.FromResult(0);
        public Task<bool> EmailExistsAsync(string email, int excludeDoctorId = 0)
            => Task.FromResult(string.Equals(email.Trim(), "alice.mensah@hms.example", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class FakeDepartmentRepo : IDepartmentRepository
    {
        private readonly Department _dept = new() { DepartmentId = 1, Name = "Pediatrics" };
        public Task<IReadOnlyList<Department>> ListAsync() => Task.FromResult<IReadOnlyList<Department>>([_dept]);
        public Task<Department?> FindAsync(int id) => Task.FromResult<Department?>(id == 1 ? _dept : null);
        public Task AddAsync(Department entity) => Task.CompletedTask;
        public void Remove(Department entity) { }
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<IRepositoryTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
            => Task.FromResult<IRepositoryTransaction>(new FakeTx());
        public Task<IReadOnlyList<Department>> SearchAsync(string term) => Task.FromResult<IReadOnlyList<Department>>([_dept]);
        public Task<IReadOnlyDictionary<int, int>> GetDoctorCountsAsync() => Task.FromResult<IReadOnlyDictionary<int, int>>(new Dictionary<int, int>());
        public Task<bool> NameExistsAsync(string name, int excludeDepartmentId = 0) => Task.FromResult(false);
    }

    private sealed class FakePatientRepo : IPatientRepository
    {
        public Task<IReadOnlyList<Patient>> ListAsync() => Task.FromResult<IReadOnlyList<Patient>>([]);
        public Task<Patient?> FindAsync(int id) => Task.FromResult<Patient?>(new Patient { PatientId = id, FullName = $"Patient {id}" });
        public Task AddAsync(Patient entity) => Task.CompletedTask;
        public void Remove(Patient entity) { }
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<IRepositoryTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
            => Task.FromResult<IRepositoryTransaction>(new FakeTx());
        public Task<IReadOnlyList<Patient>> SearchAsync(string term) => Task.FromResult<IReadOnlyList<Patient>>([]);
        public Task<PatientRelations> GetRelationsAsync(int patientId) => Task.FromResult(new PatientRelations(0, 0, 0));
        public Task<PatientSummaryDto?> GetSummaryAsync(int patientId) => Task.FromResult<PatientSummaryDto?>(null);
        public Task<IReadOnlyList<Patient>> FindPotentialDuplicatesAsync(string fullName, DateTime dateOfBirth, string phoneNumber, int excludePatientId = 0)
            => Task.FromResult<IReadOnlyList<Patient>>([]);
    }

    private sealed class FakeAdmissionRepo : IAdmissionRepository
    {
        private readonly AdmissionListItem _occupied = new(1, 1, "David Moyo", DateTime.Today.AddDays(-2), null, "General Ward", "G-12", null, true);
        public Task<IReadOnlyList<Admission>> ListAsync() => Task.FromResult<IReadOnlyList<Admission>>([]);
        public Task<Admission?> FindAsync(int id) => Task.FromResult<Admission?>(null);
        public Task AddAsync(Admission entity) { entity.AdmissionId = 2; return Task.CompletedTask; }
        public void Remove(Admission entity) { }
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<IRepositoryTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
            => Task.FromResult<IRepositoryTransaction>(new FakeTx());
        public Task<IReadOnlyList<AdmissionListItem>> ListWithNamesAsync() => Task.FromResult<IReadOnlyList<AdmissionListItem>>([_occupied]);
        public Task<IReadOnlyList<AdmissionListItem>> SearchWithNamesAsync(string term) => Task.FromResult<IReadOnlyList<AdmissionListItem>>([]);
        public Task<Admission?> FindActiveAsync(int patientId, int excludeAdmissionId = 0) => Task.FromResult<Admission?>(null);
        public Task<AdmissionListItem?> FindActiveInRoomAsync(string ward, string roomNumber, int excludeAdmissionId = 0)
            => Task.FromResult(
                string.Equals(ward.Trim(), "General Ward", StringComparison.OrdinalIgnoreCase)
                && string.Equals(roomNumber.Trim(), "G-12", StringComparison.OrdinalIgnoreCase)
                && excludeAdmissionId != 1
                    ? _occupied
                    : null);
        public Task<bool> PatientExistsAsync(int patientId) => Task.FromResult(patientId is 1 or 2);
    }

    private sealed class FakeBillRepo : IBillRepository
    {
        public Bill Bill1 { get; } = new()
        {
            BillId = 1,
            PatientId = 1,
            ServiceDescription = "Ward stay",
            TotalAmount = 500m,
            BillDate = DateTime.Today,
            Status = Bill.StatusPartial
        };
        public List<Payment> Payments { get; } = [new Payment { PaymentId = 1, BillId = 1, AmountPaid = 200m, PaymentDate = DateTime.Today, PaymentMethod = Payment.MethodCash }];

        public Task<IReadOnlyList<Bill>> ListAsync() => Task.FromResult<IReadOnlyList<Bill>>([Bill1]);
        public Task<Bill?> FindAsync(int id) => Task.FromResult<Bill?>(id == 1 ? Bill1 : null);
        public Task AddAsync(Bill entity) => Task.CompletedTask;
        public void Remove(Bill entity) { }
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<IRepositoryTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
            => Task.FromResult<IRepositoryTransaction>(new FakeTx());
        public Task<IReadOnlyList<BillListItem>> ListWithNamesAsync() => Task.FromResult<IReadOnlyList<BillListItem>>([]);
        public Task<IReadOnlyList<BillListItem>> SearchWithNamesAsync(string term) => Task.FromResult<IReadOnlyList<BillListItem>>([]);
        public Task<bool> PatientExistsAsync(int patientId) => Task.FromResult(patientId is 1 or 2);
        public Task<int> CountPaymentsAsync(int billId) => Task.FromResult(Payments.Count(p => p.BillId == billId));
        public Task<BillReceiptDto?> GetReceiptAsync(int billId) => Task.FromResult<BillReceiptDto?>(null);
    }

    private sealed class FakePaymentRepo(FakeBillRepo bills) : IPaymentRepository
    {
        private int _nextId = 2;
        public Task<IReadOnlyList<Payment>> ListAsync() => Task.FromResult<IReadOnlyList<Payment>>(bills.Payments);
        public Task<Payment?> FindAsync(int id) => Task.FromResult(bills.Payments.FirstOrDefault(p => p.PaymentId == id));
        public Task AddAsync(Payment entity) { entity.PaymentId = _nextId++; bills.Payments.Add(entity); return Task.CompletedTask; }
        public void Remove(Payment entity) => bills.Payments.Remove(entity);
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<IRepositoryTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
            => Task.FromResult<IRepositoryTransaction>(new FakeTx());
        public Task<IReadOnlyList<PaymentListItem>> ListForBillAsync(int billId) => Task.FromResult<IReadOnlyList<PaymentListItem>>([]);
        public Task<decimal> SumForBillAsync(int billId) => Task.FromResult(bills.Payments.Where(p => p.BillId == billId).Sum(p => p.AmountPaid));
    }
}
