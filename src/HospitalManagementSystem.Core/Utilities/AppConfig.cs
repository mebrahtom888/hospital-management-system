using Microsoft.Extensions.Configuration;

namespace HospitalManagementSystem.Utilities;

/// <summary>
/// Central access to appsettings.json (single source of truth shared by the
/// UI and the design-time EF Core tools).
/// </summary>
public static class AppConfig
{
    private static readonly Lazy<IConfigurationRoot> Configuration = new(LoadConfiguration);

    public static string ConnectionString =>
        Configuration.Value.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Connection string 'DefaultConnection' is missing from appsettings.json.");

    public static string HospitalName =>
        Configuration.Value["HospitalSettings:HospitalName"] ?? "City General Hospital";

    /// <summary>Minutes of buffer that must separate two appointments of the same doctor.</summary>
    public static int AppointmentConflictMinutes =>
        int.TryParse(Configuration.Value["HospitalSettings:AppointmentConflictMinutes"], out var minutes)
            && minutes > 0
            ? minutes
            : 30;

    /// <summary>Optional demo login hint; disabled by default for security.</summary>
    public static bool ShowDemoHint =>
        bool.TryParse(Configuration.Value["HospitalSettings:ShowDemoHint"], out var show) && show;

    private static IConfigurationRoot LoadConfiguration()
    {
        var directory = FindAppSettingsDirectory();
        return new ConfigurationBuilder()
            .SetBasePath(directory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();
    }

    /// <summary>
    /// appsettings.json is copied to the build output of both projects, but tools
    /// may run from the project or solution folder, so search upwards as a fallback.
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
