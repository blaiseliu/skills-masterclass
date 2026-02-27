using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Communication;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Agents;

/// <summary>
/// Agent responsible for due diligence checks (title, zoning, flood, inspection).
/// </summary>
public class DueDiligenceAgent : BaseRealEstateAgent
{
    public override string Name => "DueDiligence";
    public override string Role => "Property Risk Assessment";

    public override string SystemPrompt => """
        You are a thorough due diligence specialist with expertise in:
        - Title search and lien identification
        - Zoning compliance verification
        - Flood zone assessment
        - Property condition evaluation
        - Risk identification and mitigation

        Always identify:
        1. Title status and any encumbrances
        2. Zoning compliance for rental use
        3. Flood zone status
        4. Property condition concerns
        5. Risk factors with severity levels

        Severity levels:
        - Critical: Must be resolved before purchase
        - High: Significant impact on value or use
        - Medium: Should be addressed but not blocking
        - Low: Minor concern, can be managed
        """;

    public DueDiligenceAgent(Kernel kernel, ILogger<DueDiligenceAgent> logger, ITelemetry telemetry)
        : base(kernel, logger, telemetry)
    {
    }

    public override async Task<AgentResponse> ProcessAsync(
        AgentMessage message,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var property = message.GetData<Property>();

        if (property == null)
        {
            return AgentResponse.FailureResponse(Name, "No property data in message");
        }

        try
        {
            var result = await PerformDueDiligence(property, cancellationToken);

            stopwatch.Stop();

            return AgentResponse.SuccessResponse(
                Name,
                result,
                result.Confidence,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "DueDiligence failed for {Address}", property.Address);
            return AgentResponse.FailureResponse(Name, ex.Message);
        }
    }

    private async Task<DueDiligenceResult> PerformDueDiligence(
        Property property,
        CancellationToken cancellationToken)
    {
        // Simulate due diligence checks
        // In production, these would call actual APIs

        var titleStatus = CheckTitle(property);
        var zoningVerified = CheckZoning(property);
        var (inFloodZone, floodZoneType) = CheckFloodZone(property);
        var risks = IdentifyRisks(property, titleStatus, zoningVerified, inFloodZone);
        var inspectionNotes = GenerateInspectionNotes(property);

        var hasBlockingIssues = risks.Any(r => r.Severity == SeverityLevel.Critical);
        var hasTitleIssues = titleStatus != TitleStatus.Clear;

        var recommendation = DetermineRecommendation(risks, hasBlockingIssues);

        var conditions = GenerateConditions(risks, titleStatus, inFloodZone);

        var confidence = CalculateConfidence(titleStatus, zoningVerified, risks);

        return new DueDiligenceResult
        {
            TitleStatus = titleStatus,
            ZoningVerified = zoningVerified,
            InFloodZone = inFloodZone,
            FloodZoneType = floodZoneType,
            Risks = risks,
            HasBlockingIssues = hasBlockingIssues,
            HasTitleIssues = hasTitleIssues,
            InspectionNotes = inspectionNotes,
            Recommendation = recommendation,
            Confidence = confidence,
            Conditions = conditions
        };
    }

    private TitleStatus CheckTitle(Property property)
    {
        // Simulate title check
        var random = new Random((property.Address + "title").GetHashCode());
        var roll = random.NextDouble();

        // 85% clear, 10% liens, 5% encumbrances
        if (roll < 0.85) return TitleStatus.Clear;
        if (roll < 0.95) return TitleStatus.HasLiens;
        return TitleStatus.HasEncumbrances;
    }

    private bool CheckZoning(Property property)
    {
        // Simulate zoning check
        // In production, would call county zoning API
        var random = new Random((property.Address + "zoning").GetHashCode());
        return random.NextDouble() > 0.1; // 90% verified
    }

    private (bool inFloodZone, string? zoneType) CheckFloodZone(Property property)
    {
        // Simulate flood zone check
        var random = new Random((property.Address + "flood").GetHashCode());
        var roll = random.NextDouble();

        if (roll < 0.85) return (false, null);
        if (roll < 0.92) return (true, "AE");
        if (roll < 0.96) return (true, "X");
        return (true, "A");
    }

    private List<RiskFactor> IdentifyRisks(
        Property property,
        TitleStatus titleStatus,
        bool zoningVerified,
        bool inFloodZone)
    {
        var risks = new List<RiskFactor>();

        // Title risks
        if (titleStatus == TitleStatus.HasLiens)
        {
            risks.Add(new RiskFactor
            {
                Category = RiskCategory.Legal,
                Description = "Property has recorded liens that must be cleared before closing",
                Severity = SeverityLevel.High,
                Mitigation = "Request lien payoff amounts and ensure cleared at closing"
            });
        }
        else if (titleStatus == TitleStatus.HasEncumbrances)
        {
            risks.Add(new RiskFactor
            {
                Category = RiskCategory.Legal,
                Description = "Property has encumbrances or easements that may affect use",
                Severity = SeverityLevel.Medium,
                Mitigation = "Review title commitment for encumbrance details"
            });
        }

        // Zoning risks
        if (!zoningVerified)
        {
            risks.Add(new RiskFactor
            {
                Category = RiskCategory.Legal,
                Description = "Unable to verify zoning allows single-family rental use",
                Severity = SeverityLevel.High,
                Mitigation = "Contact county zoning office for verification"
            });
        }

        // Flood risks
        if (inFloodZone)
        {
            risks.Add(new RiskFactor
            {
                Category = RiskCategory.Location,
                Description = "Property located in FEMA flood zone",
                Severity = SeverityLevel.Medium,
                Mitigation = "Budget for flood insurance, verify elevation certificate"
            });
        }

        // Age-related risks
        var age = DateTime.Now.Year - property.YearBuilt;
        if (age > 50)
        {
            risks.Add(new RiskFactor
            {
                Category = RiskCategory.Physical,
                Description = $"Older home ({property.YearBuilt}) may have foundation, electrical, or plumbing issues",
                Severity = SeverityLevel.Medium,
                Mitigation = "Schedule comprehensive inspection, budget for updates"
            });
        }
        else if (age > 30)
        {
            risks.Add(new RiskFactor
            {
                Category = RiskCategory.Physical,
                Description = "Home may need roof, HVAC, or water heater replacement",
                Severity = SeverityLevel.Low,
                Mitigation = "Request age of major systems from seller"
            });
        }

        // Market risks
        if (property.DaysOnMarket > 60)
        {
            risks.Add(new RiskFactor
            {
                Category = RiskCategory.Market,
                Description = "Extended days on market may indicate pricing or condition issues",
                Severity = SeverityLevel.Low,
                Mitigation = "Investigate reason for extended market time"
            });
        }

        return risks;
    }

    private List<string> GenerateInspectionNotes(Property property)
    {
        var notes = new List<string>();
        var age = DateTime.Now.Year - property.YearBuilt;

        if (age > 30)
        {
            notes.Add("Recommend sewer scope inspection");
            notes.Add("Check for foundation settling or cracks");
        }

        if (age > 20)
        {
            notes.Add("Verify HVAC system age and condition");
            notes.Add("Check roof age and remaining life");
        }

        if (property.SquareFeet < 1200)
        {
            notes.Add("Smaller square footage may limit tenant pool");
        }

        return notes;
    }

    private RecommendationType DetermineRecommendation(List<RiskFactor> risks, bool hasBlockingIssues)
    {
        if (hasBlockingIssues)
            return RecommendationType.Fail;

        var highRisks = risks.Count(r => r.Severity == SeverityLevel.High);
        var mediumRisks = risks.Count(r => r.Severity == SeverityLevel.Medium);

        if (highRisks > 1)
            return RecommendationType.Fail;

        if (highRisks == 1 || mediumRisks > 2)
            return RecommendationType.PassWithConditions;

        return RecommendationType.Pass;
    }

    private List<string> GenerateConditions(
        List<RiskFactor> risks,
        TitleStatus titleStatus,
        bool inFloodZone)
    {
        var conditions = new List<string>();

        if (titleStatus != TitleStatus.Clear)
        {
            conditions.Add("Clear title issues before closing");
        }

        if (inFloodZone)
        {
            conditions.Add("Obtain flood insurance quote before proceeding");
        }

        foreach (var risk in risks.Where(r => r.Severity >= SeverityLevel.Medium))
        {
            if (!string.IsNullOrEmpty(risk.Mitigation))
            {
                conditions.Add(risk.Mitigation);
            }
        }

        return conditions.Distinct().ToList();
    }

    private decimal CalculateConfidence(TitleStatus titleStatus, bool zoningVerified, List<RiskFactor> risks)
    {
        var confidence = 0.7m;

        if (titleStatus == TitleStatus.Clear) confidence += 0.1m;
        if (zoningVerified) confidence += 0.1m;

        // Reduce confidence for risks
        confidence -= risks.Count(r => r.Severity >= SeverityLevel.High) * 0.1m;
        confidence -= risks.Count(r => r.Severity == SeverityLevel.Medium) * 0.05m;

        return Math.Max(0.3m, Math.Min(0.95m, confidence));
    }
}
