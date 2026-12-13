using System.Net.Mail;

namespace HospitalManagementSystem.Utilities;

/// <summary>
/// Reusable field validation shared by every service.
/// </summary>
public static class ValidationHelper
{
    /// <summary>7-15 digits, optionally grouped with spaces, dashes or brackets.</summary>
    public static bool IsValidPhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var digits = value.Count(char.IsDigit);
        if (digits is < 7 or > 15)
        {
            return false;
        }

        return value.All(c => char.IsDigit(c) || c is '-' or ' ' or '+' or '(' or ')');
    }

    public static bool IsValidEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 100)
        {
            return false;
        }

        try
        {
            var address = new MailAddress(value.Trim());
            return string.Equals(address.Address, value.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>True when the date falls inside the given inclusive range.</summary>
    public static bool IsInRange(DateTime value, DateTime earliest, DateTime latest)
        => value.Date >= earliest.Date && value.Date <= latest.Date;
}
