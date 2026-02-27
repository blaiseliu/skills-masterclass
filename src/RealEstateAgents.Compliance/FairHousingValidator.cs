using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace RealEstateAgents.Compliance;

/// <summary>
/// Validates content for Fair Housing Act compliance.
/// </summary>
public class FairHousingValidator
{
    private readonly ILogger _logger;

    // Protected classes under Fair Housing Act
    private static readonly string[] ProtectedClasses = new[]
    {
        "race", "color", "religion", "national origin", "sex",
        "familial status", "disability", "family", "children",
        "age", "marital status"
    };

    // Patterns that may indicate discriminatory language
    private static readonly Regex[] DiscriminatoryPatterns = new[]
    {
        new Regex(@"good\s+for\s+families?", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"perfect\s+for\s+(families?|young\s+professionals?|retirees?|singles?)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"safe\s+neighborhood", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"ideal\s+for\s+(families?|children|seniors|retirees?)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"great\s+(location|area|neighborhood)\s+for\s+(kids|families|young\s+professionals?)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"up\s+and\s+coming", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"gentrify(ing|ication)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"quality\s+of\s+(residents|neighbors)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"\b(children|kids|families|seniors|young)\s+(welcome|preferred|only)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"(no|without)\s+(children|kids|pets)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"(white|black|asian|hispanic)\s+(neighborhood|area|community)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"(christian|muslim|jewish)\s+(neighborhood|community)", RegexOptions.IgnoreCase | RegexOptions.Compiled)
    };

    public FairHousingValidator(ILogger<FairHousingValidator> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Validate text for Fair Housing compliance.
    /// </summary>
    public ValidationResult Validate(string text)
    {
        var violations = new List<ValidationViolation>();
        var warnings = new List<string>();

        foreach (var pattern in DiscriminatoryPatterns)
        {
            var matches = pattern.Matches(text);
            if (matches.Count > 0)
            {
                foreach (Match match in matches)
                {
                    violations.Add(new ValidationViolation
                    {
                        Type = ViolationType.DiscriminatoryLanguage,
                        Pattern = pattern.ToString(),
                        MatchedText = match.Value,
                        Severity = SeverityLevel.High,
                        Suggestion = GetSuggestion(match.Value)
                    });
                }
            }
        }

        // Check for protected class references
        foreach (var protectedClass in ProtectedClasses)
        {
            if (text.ToLower().Contains(protectedClass))
            {
                warnings.Add($"Text references protected class: {protectedClass}. Review for context.");
            }
        }

        var result = new ValidationResult
        {
            IsValid = violations.Count == 0,
            Violations = violations,
            Warnings = warnings
        };

        if (!result.IsValid)
        {
            _logger.LogWarning(
                "Fair Housing validation failed with {Count} violations",
                violations.Count);
        }

        return result;
    }

    /// <summary>
    /// Sanitize text by removing or replacing discriminatory language.
    /// </summary>
    public string Sanitize(string text)
    {
        var sanitized = text;

        foreach (var pattern in DiscriminatoryPatterns)
        {
            sanitized = pattern.Replace(sanitized, match => GetReplacement(match.Value));
        }

        return sanitized;
    }

    private string GetSuggestion(string matchedText)
    {
        return matchedText.ToLower() switch
        {
            var s when s.Contains("family") => "Use 'spacious' or describe property features instead",
            var s when s.Contains("safe") => "Avoid subjective safety assessments; describe amenities instead",
            var s when s.Contains("young professional") => "Describe property features, not target demographics",
            var s when s.Contains("retiree") => "Describe accessibility features if relevant, not target age group",
            var s when s.Contains("up and coming") => "Use 'developing' or cite specific economic data",
            var s when s.Contains("gentrif") => "Avoid this term; cite specific neighborhood improvements instead",
            _ => "Remove or rephrase to focus on property features rather than demographics"
        };
    }

    private string GetReplacement(string matchedText)
    {
        return matchedText.ToLower() switch
        {
            var s when s.Contains("good for families") => "spacious layout",
            var s when s.Contains("safe neighborhood") => "well-maintained neighborhood",
            var s when s.Contains("up and coming") => "developing",
            _ => "[content removed for compliance]"
        };
    }
}

public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<ValidationViolation> Violations { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

public class ValidationViolation
{
    public ViolationType Type { get; set; }
    public string Pattern { get; set; } = "";
    public string MatchedText { get; set; } = "";
    public SeverityLevel Severity { get; set; }
    public string Suggestion { get; set; } = "";
}

public enum ViolationType
{
    DiscriminatoryLanguage,
    MissingDisclosure,
    GuaranteesPromises,
    UnauthorizedAdvice
}

public enum SeverityLevel
{
    Low,
    Medium,
    High,
    Critical
}
