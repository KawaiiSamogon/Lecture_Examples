using System.Text.RegularExpressions;
using LogHub.Abstractions;

namespace LogHub.Filters;

public partial class PiiMaskingFilter : ILogFilter
{
    public bool IsValid(LogEntry entry)
    {
        entry.User = Mask(entry.User);
        entry.Action = Mask(entry.Action);
        entry.Object = Mask(entry.Object);
        entry.Details = Mask(entry.Details);
        return true;
    }

    private static string Mask(string value) =>
        PhonePattern().Replace(EmailPattern().Replace(value, "***@***.***"), "**********");

    [GeneratedRegex(@"[\w.+%-]+@[\w.-]+\.\w+")]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"(?<!\w)(?:\d{10,11}|(?:\+7|8)[ -]?\(?\d{3}\)?[ -]?\d{3}[ -]?\d{2}[ -]?\d{2})(?!\w)")]
    private static partial Regex PhonePattern();
}
