using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagementSystem.Data;

/// <summary>
/// Composition helpers so the UI project never references EF Core directly.
/// </summary>
public static class HmsServiceCollectionExtensions
{
    /// <summary>Registers <see cref="HmsDbContext"/> with the configured SQL Server.</summary>
    public static IServiceCollection AddHmsDatabase(this IServiceCollection services)
    {
        services.AddDbContext<HmsDbContext>(options =>
            options.UseSqlServer(AppConfig.ConnectionString));

        return services;
    }
}
