using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Orchestration;

/// <summary>
/// Triggers for escalating deals to human review.
/// </summary>
public static class EscalationTriggers
{
    /// <summary>
    /// Maximum offer amount that can be auto-approved.
    /// </summary>
    public static decimal AutoApprovalThreshold { get; set; } = 250000;

    /// <summary>
    /// Minimum confidence required for auto-approval.
    /// </summary>
    public static decimal MinConfidenceForAutoApproval { get; set; } = 0.6m;

    /// <summary>
    /// Maximum number of conditions before escalation.
    /// </summary>
    public static int MaxConditionsWithoutEscalation { get; set; } = 3;

    /// <summary>
    /// Check if a deal requires human review.
    /// </summary>
    public static bool RequiresHumanReview(DealContext deal)
    {
        // Price thresholds
        if (deal.Property.Price > AutoApprovalThreshold)
            return true;

        if (deal.FinancialResult?.MaxOfferPrice > AutoApprovalThreshold)
            return true;

        // Any FAIL with high confidence
        if (deal.FinancialResult?.Recommendation == RecommendationType.Fail &&
            deal.FinancialResult.Confidence > 0.8m)
            return true;

        // Multiple conditional recommendations
        if (deal.GetAllConditions().Count > MaxConditionsWithoutEscalation)
            return true;

        // Unresolved title issues
        if (deal.DueDiligenceResult?.HasTitleIssues == true)
            return true;

        // Flood zone properties
        if (deal.DueDiligenceResult?.InFloodZone == true)
            return true;

        // Agent conflict
        if (deal.HasAgentConflict())
            return true;

        // Low confidence across agents
        if (deal.GetAverageConfidence() < MinConfidenceForAutoApproval)
            return true;

        return false;
    }
}
