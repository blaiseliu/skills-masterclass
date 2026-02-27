using Microsoft.Extensions.Logging;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Orchestration;

/// <summary>
/// Resolves conflicts between agent recommendations.
/// </summary>
public class ConflictResolver
{
    private readonly ILogger _logger;

    public ConflictResolver(ILogger<ConflictResolver> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Resolve conflicts in the deal context.
    /// </summary>
    public async Task<Resolution> Resolve(DealContext context)
    {
        var conflicts = IdentifyConflicts(context);

        if (!conflicts.Any())
        {
            return Resolution.Unanimous(
                context.FinancialResult?.Recommendation ?? RecommendationType.InsufficientData);
        }

        // Log conflicts for audit
        foreach (var conflict in conflicts)
        {
            _logger.LogInformation(
                "Conflict detected in deal {DealId}: {Description}",
                context.DealId, conflict.Description);
        }

        // Apply resolution rules in priority order
        foreach (var conflict in conflicts.OrderBy(c => c.Priority))
        {
            var resolution = ApplyResolutionRule(conflict, context);

            if (resolution.RequiresEscalation)
            {
                context.Log("ConflictResolver", $"Escalating conflict: {conflict.Description}");
                return Resolution.Escalate(conflict, resolution.Reason);
            }

            if (resolution.IsBlocking)
            {
                return Resolution.Blocking(conflict, resolution.Reason);
            }
        }

        // Non-blocking conflicts - merge conditions
        return Resolution.Merged(
            recommendation: DetermineFinalRecommendation(context, conflicts),
            conditions: context.GetAllConditions());
    }

    private List<AgentConflict> IdentifyConflicts(DealContext context)
    {
        var conflicts = new List<AgentConflict>();

        // Check for recommendation conflicts
        var recommendations = new[]
        {
            context.FinancialResult?.Recommendation,
            context.DueDiligenceResult?.Recommendation,
            context.ComplianceResult?.Recommendation
        }.Where(r => r.HasValue).Select(r => r!.Value).ToList();

        if (recommendations.Distinct().Count() > 1)
        {
            conflicts.Add(new AgentConflict
            {
                Type = ConflictType.RecommendationMismatch,
                Description = $"Agents disagree: {string.Join(", ", recommendations)}",
                Priority = 1
            });
        }

        // Check for confidence gap
        var confidences = new[]
        {
            context.FinancialResult?.Confidence,
            context.DueDiligenceResult?.Confidence,
            context.ComplianceResult?.Confidence
        }.Where(c => c.HasValue).Select(c => c!.Value).ToList();

        if (confidences.Any() && confidences.Max() - confidences.Min() > 0.3m)
        {
            conflicts.Add(new AgentConflict
            {
                Type = ConflictType.ConfidenceGap,
                Description = $"Confidence gap: {confidences.Min():P0} to {confidences.Max():P0}",
                Priority = 2
            });
        }

        // Check for blocking issues
        if (context.DueDiligenceResult?.HasBlockingIssues == true)
        {
            conflicts.Add(new AgentConflict
            {
                Type = ConflictType.BlockingIssue,
                Description = "Due diligence found blocking issue",
                Priority = 0 // Highest priority
            });
        }

        return conflicts;
    }

    private ConflictResolution ApplyResolutionRule(AgentConflict conflict, DealContext context)
    {
        return conflict.Type switch
        {
            ConflictType.BlockingIssue =>
                ConflictResolution.Blocking("Blocking issue must be resolved before proceeding"),

            ConflictType.RecommendationMismatch when
                context.DueDiligenceResult?.Recommendation == RecommendationType.Fail =>
                ConflictResolution.Blocking("Due diligence failure overrides financial analysis"),

            ConflictType.RecommendationMismatch =>
                ConflictResolution.Conditional(
                    "Agents disagree - merge conditions and escalate",
                    requiresEscalation: context.GetAllConditions().Count > 3),

            ConflictType.ConfidenceGap =>
                ConflictResolution.Escalate("Large confidence gap requires human review"),

            _ => ConflictResolution.Proceed()
        };
    }

    private RecommendationType DetermineFinalRecommendation(DealContext context, List<AgentConflict> conflicts)
    {
        // If any agent says FAIL, default to conditional pass
        if (context.FinancialResult?.Recommendation == RecommendationType.Fail ||
            context.DueDiligenceResult?.Recommendation == RecommendationType.Fail ||
            context.ComplianceResult?.Recommendation == RecommendationType.Fail)
        {
            return RecommendationType.PassWithConditions;
        }

        // If all say PASS, return PASS
        if (context.FinancialResult?.Recommendation == RecommendationType.Pass &&
            context.DueDiligenceResult?.Recommendation == RecommendationType.Pass &&
            context.ComplianceResult?.Recommendation == RecommendationType.Pass)
        {
            return RecommendationType.Pass;
        }

        // Default to conditional
        return RecommendationType.PassWithConditions;
    }
}

public enum ConflictType
{
    BlockingIssue,
    RecommendationMismatch,
    ConfidenceGap
}

public class AgentConflict
{
    public ConflictType Type { get; set; }
    public string Description { get; set; } = "";
    public int Priority { get; set; }
}

public class ConflictResolution
{
    public bool IsBlocking { get; private init; }
    public bool RequiresEscalation { get; private init; }
    public string Reason { get; private init; } = "";

    public static ConflictResolution Proceed() => new() { Reason = "No resolution needed" };

    public static ConflictResolution Blocking(string reason) => new()
    {
        IsBlocking = true,
        Reason = reason
    };

    public static ConflictResolution Escalate(string reason) => new()
    {
        RequiresEscalation = true,
        Reason = reason
    };

    public static ConflictResolution Conditional(string reason, bool requiresEscalation = false) => new()
    {
        RequiresEscalation = requiresEscalation,
        Reason = reason
    };
}

public class Resolution
{
    public RecommendationType Recommendation { get; init; }
    public bool RequiresEscalation { get; init; }
    public string? Reason { get; init; }
    public List<string> Conditions { get; init; } = new();
    public AgentConflict? Conflict { get; init; }

    public static Resolution Unanimous(RecommendationType recommendation) => new()
    {
        Recommendation = recommendation,
        RequiresEscalation = false
    };

    public static Resolution Merged(RecommendationType recommendation, List<string> conditions) => new()
    {
        Recommendation = recommendation,
        Conditions = conditions,
        RequiresEscalation = conditions.Count > 3
    };

    public static Resolution Escalate(AgentConflict conflict, string reason) => new()
    {
        Recommendation = RecommendationType.PassWithConditions,
        RequiresEscalation = true,
        Reason = reason,
        Conflict = conflict
    };

    public static Resolution Blocking(AgentConflict conflict, string reason) => new()
    {
        Recommendation = RecommendationType.Fail,
        Reason = reason,
        Conflict = conflict
    };
}
