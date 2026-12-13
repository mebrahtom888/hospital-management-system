using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Data;

/// <summary>
/// Design-time factory used by the EF Core CLI (dotnet ef migrations ...).
/// It reads the connection string from appsettings.json so migrations can be
/// created without launching the Windows Forms application.
/// </summary>
public class HmsDbContextFactory : IDesignTimeDbContextFactory<HmsDbContext>
{
    public HmsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<HmsDbContext>()
            .UseSqlServer(AppConfig.ConnectionString)
            .Options;

        return new HmsDbContext(options);
    }
}
