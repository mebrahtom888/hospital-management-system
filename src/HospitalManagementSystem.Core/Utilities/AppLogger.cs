namespace HospitalManagementSystem.Utilities;

/// <summary>
/// Tiny append-only file logger: one file per day under
/// <c>logs/hms-yyyyMMdd.log</c> next to the executable. Used for failed
/// logins, database errors and anything unexpected, so problems survive
/// after the error dialog is dismissed.
///
/// Safety rules:
/// - never throws (a broken logger must not take the app down),
/// - thread-safe (WinForms events can fire on different threads),
/// - NEVER logs passwords - only usernames and error details.
/// </summary>
public static class AppLogger
{
    private static readonly object Gate = new();

    public static string LogDirectory =>
        Path.Combine(AppContext.BaseDirectory, "logs");

    public static string LogFilePath =>
        Path.Combine(LogDirectory, $"hms-{DateTime.Now:yyyyMMdd}.log");

    /// <summary>Writes one timestamped line. Swallows any I/O failure.</summary>
    public static void Log(string level, string message)
    {
        try
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";

            lock (Gate)
            {
                Directory.CreateDirectory(LogDirectory);
                File.AppendAllText(LogFilePath, line + Environment.NewLine);
            }
        }
        catch
        {
            // Logging is best-effort: never let it break the application.
        }
    }

    /// <summary>Full exception detail goes to the file; users only see safe messages.</summary>
    public static void LogError(string context, Exception ex)
        => Log("ERROR", $"{context}: {ex}");

    /// <summary>Records an operational audit trail entry attributed to the signed-in user.</summary>
    public static void Audit(string action, string details)
    {
        var actor = SessionManager.CurrentUser?.Username ?? "system";
        Log("AUDIT", $"actor='{actor}' action='{action}' {details}");
    }
}
