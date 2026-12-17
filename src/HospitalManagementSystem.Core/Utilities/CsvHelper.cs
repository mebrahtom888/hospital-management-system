namespace HospitalManagementSystem.Utilities;

/// <summary>
/// Safe CSV cell formatting with formula-injection protection for spreadsheet exports.
/// </summary>
public static class CsvHelper
{
    private static readonly char[] FormulaPrefixes = ['=', '+', '-', '@', '\t', '\r'];

    /// <summary>
    /// Neutralizes spreadsheet formula prefixes and properly quotes cells containing
    /// commas, quotes, or line breaks.
    /// </summary>
    public static string EscapeCell(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var safe = value.Length > 0 && FormulaPrefixes.Contains(value[0])
            ? "'" + value
            : value;

        return safe.Contains(',') || safe.Contains('"') || safe.Contains('\n') || safe.Contains('\r')
            ? "\"" + safe.Replace("\"", "\"\"") + "\""
            : safe;
    }
}
