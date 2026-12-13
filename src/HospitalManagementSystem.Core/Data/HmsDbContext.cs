using HospitalManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Data;

/// <summary>
/// Entity Framework Core database context for the Hospital Management System.
/// All relationships, data types, indexes and constraints are configured
/// with the Fluent API in <see cref="OnModelCreating"/>.
/// </summary>
public class HmsDbContext : DbContext
{
    public HmsDbContext(DbContextOptions<HmsDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Admission> Admissions => Set<Admission>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureUsers(modelBuilder);
        ConfigureDepartments(modelBuilder);
        ConfigureDoctors(modelBuilder);
        ConfigurePatients(modelBuilder);
        ConfigureAppointments(modelBuilder);
        ConfigureAdmissions(modelBuilder);
        ConfigureBills(modelBuilder);
        ConfigurePayments(modelBuilder);
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users", t => t.HasCheckConstraint(
                "CK_Users_Role", "[Role] IN ('Admin', 'Staff')"));
            entity.HasKey(u => u.UserId);

            entity.Property(u => u.Username).HasMaxLength(50).IsRequired();
            entity.HasIndex(u => u.Username).IsUnique();

            entity.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
            entity.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(20).IsRequired();
            entity.Property(u => u.IsActive).HasDefaultValue(true);
            entity.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });
    }

    private static void ConfigureDepartments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("Departments");
            entity.HasKey(d => d.DepartmentId);

            entity.Property(d => d.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(d => d.Name).IsUnique();

            entity.Property(d => d.Description).HasMaxLength(250);
            entity.Property(d => d.Location).HasMaxLength(100);
        });
    }

    private static void ConfigureDoctors(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.ToTable("Doctors");
            entity.HasKey(d => d.DoctorId);

            entity.Property(d => d.FullName).HasMaxLength(100).IsRequired();
            entity.Property(d => d.Specialization).HasMaxLength(100).IsRequired();
            entity.Property(d => d.PhoneNumber).HasMaxLength(20).IsRequired();
            entity.Property(d => d.Email).HasMaxLength(100).IsRequired();
            entity.HasIndex(d => d.Email).IsUnique();

            entity.HasIndex(d => d.DepartmentId);

            // One department -> many doctors. Deleting a department that still
            // has doctors is blocked to protect hospital records.
            entity.HasOne(d => d.Department)
                  .WithMany(dep => dep.Doctors)
                  .HasForeignKey(d => d.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .IsRequired();
        });
    }

    private static void ConfigurePatients(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("Patients", t => t.HasCheckConstraint(
                "CK_Patients_Gender", "[Gender] IN ('Male', 'Female', 'Other')"));
            entity.HasKey(p => p.PatientId);

            entity.Property(p => p.FullName).HasMaxLength(100).IsRequired();
            entity.Property(p => p.Gender).HasMaxLength(20).IsRequired();
            entity.Property(p => p.DateOfBirth).HasColumnType("date").IsRequired();
            entity.Property(p => p.Address).HasMaxLength(250).IsRequired();
            entity.Property(p => p.PhoneNumber).HasMaxLength(20).IsRequired();
            entity.HasIndex(p => p.PhoneNumber);

            entity.Property(p => p.RegistrationDate).HasDefaultValueSql("GETUTCDATE()");
        });
    }

    private static void ConfigureAppointments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.ToTable("Appointments", t => t.HasCheckConstraint(
                "CK_Appointments_Status", "[Status] IN ('Scheduled', 'Completed', 'Cancelled')"));
            entity.HasKey(a => a.AppointmentId);

            entity.Property(a => a.AppointmentDateTime).IsRequired();
            entity.Property(a => a.Status).HasMaxLength(20).IsRequired();
            entity.Property(a => a.Status).HasDefaultValue(Appointment.StatusScheduled);
            entity.Property(a => a.Notes).HasMaxLength(500);

            // One patient -> many appointments (restrict prevents losing history).
            entity.HasOne(a => a.Patient)
                  .WithMany(p => p.Appointments)
                  .HasForeignKey(a => a.PatientId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .IsRequired();

            // One doctor -> many appointments.
            entity.HasOne(a => a.Doctor)
                  .WithMany(d => d.Appointments)
                  .HasForeignKey(a => a.DoctorId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .IsRequired();

            // Fast conflict lookups for a doctor at a given date/time.
            entity.HasIndex(a => new { a.DoctorId, a.AppointmentDateTime });
        });
    }

    private static void ConfigureAdmissions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Admission>(entity =>
        {
            entity.ToTable("Admissions", t => t.HasCheckConstraint(
                "CK_Admissions_Dates", "[DischargeDate] IS NULL OR [DischargeDate] >= [AdmissionDate]"));
            entity.HasKey(a => a.AdmissionId);

            entity.Property(a => a.AdmissionDate).IsRequired();
            entity.Property(a => a.DischargeDate);
            entity.Property(a => a.Ward).HasMaxLength(50).IsRequired();
            entity.Property(a => a.RoomNumber).HasMaxLength(20).IsRequired();
            entity.Property(a => a.Notes).HasMaxLength(500);

            entity.HasIndex(a => a.PatientId);

            // A patient can be admitted multiple times over time.
            entity.HasOne(a => a.Patient)
                  .WithMany(p => p.Admissions)
                  .HasForeignKey(a => a.PatientId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .IsRequired();
        });
    }

    private static void ConfigureBills(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bill>(entity =>
        {
            entity.ToTable("Bills", t =>
            {
                t.HasCheckConstraint("CK_Bills_TotalAmount", "[TotalAmount] >= 0");
                t.HasCheckConstraint("CK_Bills_Status", "[Status] IN ('Unpaid', 'Partial', 'Paid')");
            });
            entity.HasKey(b => b.BillId);

            entity.Property(b => b.ServiceDescription).HasMaxLength(250).IsRequired();
            entity.Property(b => b.TotalAmount).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(b => b.BillDate).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(b => b.Status).HasMaxLength(20).IsRequired();
            entity.Property(b => b.Status).HasDefaultValue(Bill.StatusUnpaid);

            entity.HasIndex(b => b.PatientId);

            // One patient -> many bills.
            entity.HasOne(b => b.Patient)
                  .WithMany(p => p.Bills)
                  .HasForeignKey(b => b.PatientId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .IsRequired();
        });
    }

    private static void ConfigurePayments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments", t =>
            {
                t.HasCheckConstraint("CK_Payments_AmountPaid", "[AmountPaid] > 0");
                t.HasCheckConstraint("CK_Payments_PaymentMethod",
                    "[PaymentMethod] IN ('Cash', 'Card', 'BankTransfer')");
            });
            entity.HasKey(p => p.PaymentId);

            entity.Property(p => p.AmountPaid).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(p => p.PaymentDate).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(p => p.PaymentMethod).HasMaxLength(30).IsRequired();
            entity.Property(p => p.ReferenceNumber).HasMaxLength(50);

            entity.HasIndex(p => p.BillId);

            // One bill -> many payments (payment history is never cascaded away).
            entity.HasOne(p => p.Bill)
                  .WithMany(b => b.Payments)
                  .HasForeignKey(p => p.BillId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .IsRequired();
        });
    }
}
