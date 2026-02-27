using System.Text.Json;
using System.Text.RegularExpressions;

namespace RealEstateAgents.Compliance;

/// <summary>
/// Redacts personally identifiable information (PII) from content.
/// </summary>
public interface IPiiRedactor
{
    string RedactAddress(string address);
    string RedactOwnerName(string name);
    string RedactPhone(string phone);
    string RedactEmail(string email);
    string RedactSsn(string text);
    object RedactSensitive(object data);
}

public class PiiRedactor : IPiiRedactor
{
    private static readonly Regex SsnPattern = new(@"\b\d{3}-\d{2}-\d{4}\b", RegexOptions.Compiled);
    private static readonly Regex PhonePattern = new(@"\b\d{3}[-.]?\d{3}[-.]?\d{4}\b", RegexOptions.Compiled);
    private static readonly Regex EmailPattern = new(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b", RegexOptions.Compiled);

    public string RedactAddress(string address)
    {
        // Keep city/state, redact street number
        return Regex.Replace(address, @"\d+", "[NUM]");
    }

    public string RedactOwnerName(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Length <= 2)
            return "***";

        return $"{name[0]}***{name[^1]}";
    }

    public string RedactPhone(string phone)
    {
        return "***-***-" + phone[^4..];
    }

    public string RedactEmail(string email)
    {
        if (string.IsNullOrEmpty(email) || !email.Contains('@'))
            return "***@***.***";

        var parts = email.Split('@');
        var localPart = parts[0];
        var domain = parts[1];

        var redactedLocal = localPart.Length > 2
            ? $"{localPart[0]}***{localPart[^1]}"
            : "***";

        return $"{redactedLocal}@{domain}";
    }

    public string RedactSsn(string text)
    {
        return SsnPattern.Replace(text, "***-**-****");
    }

    public object RedactSensitive(object data)
    {
        if (data == null) return null!;

        if (data is string text)
        {
            text = RedactSsn(text);
            text = PhonePattern.Replace(text, "***-***-****");
            text = EmailPattern.Replace(text, m => RedactEmail(m.Value));
            return text;
        }

        if (data is Dictionary<string, object> dict)
        {
            var redacted = new Dictionary<string, object>();
            foreach (var kvp in dict)
            {
                if (IsSensitiveField(kvp.Key))
                {
                    redacted[kvp.Key] = "[REDACTED]";
                }
                else
                {
                    redacted[kvp.Key] = RedactSensitive(kvp.Value);
                }
            }
            return redacted;
        }

        return data;
    }

    private static bool IsSensitiveField(string fieldName)
    {
        var sensitive = new[] { "ssn", "social_security", "phone", "email", "name", "dob", "birthdate" };
        return sensitive.Any(s => fieldName.ToLower().Contains(s));
    }
}
