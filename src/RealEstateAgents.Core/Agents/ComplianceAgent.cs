using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Communication;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Agents;

/// <summary>
/// Agent responsible for Fair Housing and regulatory compliance.
/// </summary>
public class ComplianceAgent : BaseRealEstateAgent
{
    private static readonly string[] DiscriminatoryPatterns = new[]
    {
        @"good\s+for\s+families?",
        @"perfect\s+for\s+(families?|young\s+professionals?|retirees?|singles?)",
        @"safe\s+neighborhood",
        @"ideal\s+for\s+(families?|children|seniors)",
        @"great\s+(location|area)\s+for\s+(kids|families|young)",
        @"up\s+and\s+coming",
        @"gentrify(ing|ication)",
        @"quality\s+of\s+(residents|neighbors)",
        @"protected\s+class",
        @"\b(children|kids|families|seniors|young)\s+(welcome|preferred|only)"
    };

    private static readonly string[] RequiredDisclosures = new[]
    {
        "All financial projections are estimates based on current assumptions",
        "Rent and expense projections may vary from actual results",
        "Consult with licensed professionals for legal and tax advice"
    };

    public override string Name => "Compliance";
    public override string Role => "Regulatory Compliance and Fair Housing";

    public override string SystemPrompt => """
        You are a compliance specialist focused on real estate regulations, including:
        - Fair Housing Act compliance
        - State-specific real estate requirements
        - SEC regulations for investment advice
        - Proper disclosure requirements

        NEVER:
        - Use language that could discriminate based on protected classes
        - Reference neighborhood demographics, safety, or resident quality
        - Make guarantees about investment returns
        - Provide legal or tax advice

        ALWAYS:
        - Include required disclosures in all outputs
        - Flag potential Fair Housing violations
        - Recommend professional consultation for legal/tax matters
        - Ensure all projections are marked as estimates
        """;

    public ComplianceAgent(Kernel kernel, ILogger<ComplianceAgent> logger, ITelemetry telemetry)
        : base(kernel, logger, telemetry)
    {
    }

    public override async Task<AgentResponse> ProcessAsync(
        AgentMessage message,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var property = message.GetData<Property>();
        var financialResult = message.GetData<FinancialAnalysis>("financialResult");

        if (property == null)
        {
            return AgentResponse.FailureResponse(Name, "No property data in message");
        }

        try
        {
            var result = await PerformComplianceReview(property, financialResult, cancellationToken);

            stopwatch.Stop();

            return AgentResponse.SuccessResponse(
                Name,
                result,
                result.Confidence,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Compliance check failed for {Address}", property.Address);
            return AgentResponse.FailureResponse(Name, ex.Message);
        }
    }

    private async Task<ComplianceResult> PerformComplianceReview(
        Property property,
        FinancialAnalysis? financialResult,
        CancellationToken cancellationToken)
    {
        var issues = new List<ComplianceIssue>();

        // Check financial output for compliance
        if (financialResult != null)
        {
            issues.AddRange(CheckFinancialCompliance(financialResult));
        }

        // Check property data for discriminatory language
        issues.AddRange(CheckPropertyDataCompliance(property));

        // State-specific compliance
        var state = ExtractState(property.Address);
        issues.AddRange(CheckStateCompliance(state));

        // Determine overall compliance
        var fairHousingCompliant = !issues.Any(i => i.Code.StartsWith("FH"));
        var stateCompliant = !issues.Any(i => i.Code.StartsWith("ST"));

        var recommendation = DetermineRecommendation(issues);
        var conditions = GenerateConditions(issues);
        var confidence = CalculateConfidence(issues);

        return new ComplianceResult
        {
            FairHousingCompliant = fairHousingCompliant,
            StateCompliant = stateCompliant,
            Issues = issues,
            Recommendation = recommendation,
            Confidence = confidence,
            Conditions = conditions
        };
    }

    private List<ComplianceIssue> CheckFinancialCompliance(FinancialAnalysis financialResult)
    {
        var issues = new List<ComplianceIssue>();

        // Check for guarantees or promises
        var outputText = financialResult.ToString() ?? "";

        if (outputText.Contains("guaranteed", StringComparison.OrdinalIgnoreCase) ||
            outputText.Contains("will return", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new ComplianceIssue
            {
                Code = "SEC-001",
                Description = "Output contains language that could be interpreted as a guarantee",
                Severity = SeverityLevel.High
            });
        }

        // Check for missing disclosures
        if (!outputText.Contains("estimate", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new ComplianceIssue
            {
                Code = "SEC-002",
                Description = "Financial projections not clearly marked as estimates",
                Severity = SeverityLevel.Medium
            });
        }

        return issues;
    }

    private List<ComplianceIssue> CheckPropertyDataCompliance(Property property)
    {
        var issues = new List<ComplianceIssue>();
        var textToCheck = $"{property.Address} {property.Neighborhood}".ToLower();

        foreach (var pattern in DiscriminatoryPatterns)
        {
            if (Regex.IsMatch(textToCheck, pattern, RegexOptions.IgnoreCase))
            {
                issues.Add(new ComplianceIssue
                {
                    Code = "FH-001",
                    Description = $"Potential Fair Housing violation: matches pattern '{pattern}'",
                    Severity = SeverityLevel.Critical
                });
            }
        }

        return issues;
    }

    private List<ComplianceIssue> CheckStateCompliance(string? state)
    {
        var issues = new List<ComplianceIssue>();

        // Add state-specific checks here
        // For now, just ensure state is valid
        if (string.IsNullOrEmpty(state))
        {
            issues.Add(new ComplianceIssue
            {
                Code = "ST-001",
                Description = "Unable to determine state for state-specific compliance",
                Severity = SeverityLevel.Low
            });
        }

        return issues;
    }

    private string? ExtractState(string? address)
    {
        if (string.IsNullOrEmpty(address)) return null;

        // Simple state extraction - in production would use proper address parsing
        var parts = address.Split(',');
        if (parts.Length >= 2)
        {
            var statePart = parts[^1].Trim();
            var stateCode = statePart.Split(' ').FirstOrDefault();
            return stateCode;
        }

        return null;
    }

    private RecommendationType DetermineRecommendation(List<ComplianceIssue> issues)
    {
        if (issues.Any(i => i.Severity == SeverityLevel.Critical))
            return RecommendationType.Fail;

        if (issues.Any(i => i.Severity == SeverityLevel.High))
            return RecommendationType.PassWithConditions;

        return RecommendationType.Pass;
    }

    private List<string> GenerateConditions(List<ComplianceIssue> issues)
    {
        var conditions = new List<string>();

        foreach (var issue in issues.Where(i => i.Severity >= SeverityLevel.Medium))
        {
            conditions.Add($"Resolve: {issue.Description}");
        }

        // Always add required disclosures
        conditions.AddRange(RequiredDisclosures);

        return conditions.Distinct().ToList();
    }

    private decimal CalculateConfidence(List<ComplianceIssue> issues)
    {
        var confidence = 0.95m;

        foreach (var issue in issues)
        {
            confidence -= issue.Severity switch
            {
                SeverityLevel.Critical => 0.3m,
                SeverityLevel.High => 0.15m,
                SeverityLevel.Medium => 0.05m,
                _ => 0.02m
            };
        }

        return Math.Max(0.3m, confidence);
    }

    /// <summary>
    /// Validate text for Fair Housing compliance.
    /// </summary>
    public static ValidationResult ValidateFairHousing(string text)
    {
        var violations = new List<string>();

        foreach (var pattern in DiscriminatoryPatterns)
        {
            var matches = Regex.Matches(text, pattern, RegexOptions.IgnoreCase);
            if (matches.Count > 0)
            {
                violations.Add($"Found discriminatory language matching: {pattern}");
            }
        }

        return new ValidationResult
        {
            IsValid = violations.Count == 0,
            Errors = violations
        };
    }
}

public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
}
