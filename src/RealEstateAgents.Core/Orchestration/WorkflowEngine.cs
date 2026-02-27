using Microsoft.Extensions.Logging;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Orchestration;

/// <summary>
/// Executes property analysis workflows.
/// </summary>
public class WorkflowEngine
{
    private readonly ILogger _logger;
    private readonly AgentTeam _team;

    public WorkflowEngine(AgentTeam team, ILogger<WorkflowEngine> logger)
    {
        _team = team;
        _logger = logger;
    }

    /// <summary>
    /// Execute the property evaluation pipeline.
    /// </summary>
    public async Task<PropertyAnalysisResult> ExecutePipelineAsync(
        Property property,
        InvestmentCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        criteria ??= new InvestmentCriteria();

        _logger.LogInformation(
            "Starting analysis pipeline for {Address}",
            property.Address);

        var result = await _team.AnalyzePropertyAsync(property, criteria, cancellationToken);

        // Apply final constraints
        result = ApplyFinalConstraints(result, criteria);

        _logger.LogInformation(
            "Analysis complete for {Address}: {Recommendation} (confidence: {Confidence:P0})",
            property.Address, result.Recommendation, result.ConfidenceScore);

        return result;
    }

    private PropertyAnalysisResult ApplyFinalConstraints(
        PropertyAnalysisResult result,
        InvestmentCriteria criteria)
    {
        // Cap max offer at criteria limit
        if (result.MaxOfferPrice > criteria.MaxPurchasePrice)
        {
            result.MaxOfferPrice = criteria.MaxPurchasePrice;
            result.Flags.Add("OFFER_CAPPED_AT_MAX_PURCHASE_PRICE");
        }

        // Require human approval for high values
        if (result.MaxOfferPrice > EscalationTriggers.AutoApprovalThreshold)
        {
            result.RequiresHumanApproval = true;
            result.SafetyFlags.Add("EXCEEDS_AUTO_APPROVAL_THRESHOLD");
        }

        // Check data freshness (would be set by actual implementation)
        // For now, skip this check

        return result;
    }
}
