using System.Data.Common;

namespace HospitalManagementSystem.Utilities;

/// <summary>
/// Turns raw ADO.NET/EF exceptions into messages that are safe to show users.
/// Shared by every service so error handling stays consistent.
/// </summary>
public static class DbErrorHelper
{
    /// <summary>The database rejected the change (constraint, foreign key, duplicate key...).</summary>
    public static string Database(Exception ex)
    {
        // Full detail goes to the log file; the user only sees a safe summary.
        AppLogger.LogError("Database", ex);
        var detail = Truncate(ex.InnerException?.Message ?? ex.Message, 250);
        return $"A database error occurred while saving:\n{detail}";
    }

    /// <summary>SQL Server could not be reached at all.</summary>
    public static string Connection(DbException ex)
    {
        AppLogger.LogError("DatabaseConnection", ex);
        return "Cannot reach the database server.\n\n" +
               "Verify that SQL Server is running and the connection string in appsettings.json is correct.\n\n" +
               $"Detail: {Truncate(ex.Message, 200)}";
    }

    public static string Truncate(string value, int maxLength)
    {
        value = value.Trim();
        return value.Length > maxLength ? value[..maxLength] + "..." : value;
    }
}
