using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagementSystem.Data;

/// <summary>
/// Composition helpers so the UI project never references EF Core directly.
/// </summary>
public static class HmsServiceCollectionExtensions
{
    /// <summary>
    /// Reads appsettings.json (searching the output and parent directories)
    /// and registers <see cref="HmsDbContext"/> with the configured SQL Server.
    /// </summary>
    public static IServiceCollection AddHmsDatabase(this IServiceCollection services)
    {
        var connectionString = LoadConnectionString();
        services.AddDbContext<HmsDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }

    public static string LoadConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(FindAppSettingsDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        return configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is missing from appsettings.json.");
    }

    /// <summary>
    /// appsettings.json is copied to the build output of both projects,
    /// but tools may run from the project or solution folder, so search
    /// upwards from the current binary as a fallback.
    /// </summary>
    private static string FindAppSettingsDirectory()
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                if (File.Exists(Path.Combine(dir.FullName, "appsettings.json")))
                {
                    return dir.FullName;
                }
            }
        }

        throw new FileNotFoundException(
            "appsettings.json was not found in the output directory or any parent directory.");
    }
}
