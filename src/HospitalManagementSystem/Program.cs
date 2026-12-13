using HospitalManagementSystem.Data;
using HospitalManagementSystem.Forms;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagementSystem;

static class Program
{
    /// <summary>
    /// Application entry point: configures services, creates/seeds the database,
    /// then runs the login -> dashboard -> logout loop.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Global safety net: any unhandled exception is written to the daily
        // log file and shown to the user instead of silently vanishing.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) =>
        {
            AppLogger.LogError("UIThread", args.Exception);
            MessageBox.Show(
                $"An unexpected error occurred:\n\n{args.Exception.Message}\n\n" +
                $"Details were written to:\n{AppLogger.LogFilePath}",
                "Unexpected Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                AppLogger.LogError("AppDomain", ex);
            }
            else
            {
                AppLogger.Log("FATAL", $"Unhandled exception: {e.ExceptionObject}");
            }
        };

        var services = new ServiceCollection();
        services.AddHmsDatabase();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IDoctorRepository, DoctorRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IAdmissionRepository, AdmissionRepository>();
        services.AddScoped<IAdmissionService, AdmissionService>();
        services.AddScoped<IBillRepository, BillRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IBillService, BillService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserService, UserService>();

        using var serviceProvider = services.BuildServiceProvider();

        if (!TryInitializeDatabase(serviceProvider))
        {
            return;
        }

        while (true)
        {
            // 1) Login screen
            using (var scope = serviceProvider.CreateScope())
            {
                var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
                using var loginForm = new LoginForm(authService);

                if (loginForm.ShowDialog() != DialogResult.OK)
                {
                    return; // closed without logging in -> exit application
                }
            }

            // 2) Main dashboard (closes with OK when the user logs out)
            using (var scope = serviceProvider.CreateScope())
            {
                var dashboardService = scope.ServiceProvider.GetRequiredService<IDashboardService>();
                using var dashboardForm = new DashboardForm(dashboardService, serviceProvider);

                if (dashboardForm.ShowDialog() != DialogResult.OK)
                {
                    return; // window closed -> exit application
                }
            }
        }
    }

    /// <summary>
    /// Applies pending EF Core migrations and seeds synthetic data.
    /// Returns false (after showing a friendly message) if the database
    /// server cannot be reached.
    /// </summary>
    private static bool TryInitializeDatabase(ServiceProvider serviceProvider)
    {
        try
        {
            using var scope = serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
            DbInitializer.InitializeAsync(db).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "The database could not be reached.\n\n" +
                $"{ex.Message}\n\n" +
                "Start SQL Server first:\n" +
                "    sudo docker compose up -d\n\n" +
                "The application will now close.",
                "Database Connection Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);

            return false;
        }
    }
}
