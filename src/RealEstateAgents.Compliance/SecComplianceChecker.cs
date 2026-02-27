using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace RealEstateAgents.Compliance;

/// <summary>
/// Checks for SEC compliance in investment-related communications.
/// </summary>
public class SecComplianceChecker
{
    private readonly ILogger _logger;

    // Terms that may indicate investment advice or securities
    private static readonly string[] SecuritiesTerms = new[]
    {
        "security", "investment contract", "promissory note",
        "pooling", "syndication", "fractional ownership",
        "expected return", "guaranteed return", "projected return"
    };

    // Patterns that indicate guarantees or promises
    private static readonly Regex[] GuaranteePatterns = new[]
    {
        new Regex(@"guaranteed\s+(to\s+)?(return|income|profit)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"will\s+(return|yield|profit|appreciate)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"risk[- ]?free", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"(always|never)\s+(profit|lose|appreciate)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"\d+%\s+(return|profit|appreciation)\s+(guaranteed|assured|certain)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"guarantee(s|d)?\s+.*\d+%", RegexOptions.IgnoreCase | RegexOptions.Compiled)
    };

    // Required disclosures for investment-related content
    private static readonly string[] RequiredDisclosures = new[]
    {
        "Past performance does not guarantee future results",
        "Investment involves risk including possible loss of principal",
        "This is not investment advice",
        "Consult with a qualified financial advisor"
    };

    public SecComplianceChecker(ILogger<SecComplianceChecker> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Check content for SEC compliance issues.
    /// </summary>
    public SecValidationResult Validate(string text)
    {
        var issues = new List<SecIssue>();
        var missingDisclosures = new List<string>();

        // Check for guarantee patterns
        foreach (var pattern in GuaranteePatterns)
        {
            var matches = pattern.Matches(text);
            if (matches.Count > 0)
            {
                foreach (Match match in matches)
                {
                    issues.Add(new SecIssue
                    {
                        Type = SecIssueType.GuaranteeOrPromise,
                        MatchedText = match.Value,
                        Severity = SeverityLevel.Critical,
                        Description = "Content contains language that could be interpreted as a guarantee"
                    });
                }
            }
        }

        // Check for securities terminology
        foreach (var term in SecuritiesTerms)
        {
            if (text.ToLower().Contains(term))
            {
                issues.Add(new SecIssue
                {
                    Type = SecIssueType.SecuritiesTerminology,
                    MatchedText = term,
                    Severity = SeverityLevel.High,
                    Description = $"Content contains securities-related term: {term}"
                });
            }
        }

        // Check for required disclosures
        foreach (var disclosure in RequiredDisclosures)
        {
            if (!text.ToLower().Contains(disclosure.ToLower().Split(' ')[0..3]
                .Aggregate((a, b) => $"{a} {b}")))
            {
                missingDisclosures.Add(disclosure);
            }
        }

        // Determine if content appears to be investment advice
        var isInvestmentAdvice = DetectInvestmentAdvice(text);

        var result = new SecValidationResult
        {
            IsValid = issues.All(i => i.Severity < SeverityLevel.Critical),
            Issues = issues,
            MissingDisclosures = missingDisclosures,
            AppearsToBeInvestmentAdvice = isInvestmentAdvice,
            RequiresDisclaimer = isInvestmentAdvice || issues.Any()
        };

        if (!result.IsValid)
        {
            _logger.LogWarning(
                "SEC compliance check failed with {Count} critical issues",
                issues.Count(i => i.Severity == SeverityLevel.Critical));
        }

        return result;
    }

    /// <summary>
    /// Add required disclosures to content.
    /// </summary>
    public string AddDisclosures(string text, bool isInvestmentContext = false)
    {
        var disclosures = new List<string>();

        if (isInvestmentContext)
        {
            disclosures.AddRange(RequiredDisclosures);
        }
        else
        {
            disclosures.Add("All financial projections are estimates based on current assumptions");
            disclosures.Add("Actual results may vary");
        }

        var disclosureText = "\n\n---\n**Disclosures:**\n" + string.Join("\n", disclosures.Select(d => $"- {d}"));
        return text + disclosureText;
    }

    private bool DetectInvestmentAdvice(string text)
    {
        var adviceIndicators = new[]
        {
            "you should", "i recommend", "my advice", "invest in",
            "buy this", "avoid this", "best investment"
        };

        return adviceIndicators.Any(indicator =>
            text.ToLower().Contains(indicator));
    }
}

public class SecValidationResult
{
    public bool IsValid { get; set; }
    public List<SecIssue> Issues { get; set; } = new();
    public List<string> MissingDisclosures { get; set; } = new();
    public bool AppearsToBeInvestmentAdvice { get; set; }
    public bool RequiresDisclaimer { get; set; }
}

public class SecIssue
{
    public SecIssueType Type { get; set; }
    public string MatchedText { get; set; } = "";
    public SeverityLevel Severity { get; set; }
    public string Description { get; set; } = "";
}

public enum SecIssueType
{
    GuaranteeOrPromise,
    SecuritiesTerminology,
    MissingDisclaimer,
    UnauthorizedAdvice
}
